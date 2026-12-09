# ShopFlow Architecture

This document describes how ShopFlow is structured and how a request moves through it. For the reasoning behind individual choices, see *Key Technical Decisions* in the [README](../README.md) and the decision log in [PROGRESS.md](PROGRESS.md).

## 1. Runtime view (Docker Compose)

```mermaid
flowchart LR
    user([Browser])
    subgraph compose[docker compose]
        web["web<br/>nginx: React build<br/>:3000"]
        api["api<br/>ASP.NET Core<br/>:8080"]
        worker["worker<br/>.NET Worker Service"]
        pg[(postgres<br/>PostgreSQL 17)]
        redis[(redis<br/>Redis 8)]
        mq{{rabbitmq<br/>RabbitMQ 4}}
    end
    user -->|"/ , /assets"| web
    user -->|"/api, /health"| web
    web -->|reverse proxy| api
    api -->|EF Core / Npgsql| pg
    api -->|catalog cache| redis
    api -->|outbox publisher| mq
    mq -->|order.placed| worker
```

- The browser only ever talks to **one origin** (nginx). nginx serves the static React build and proxies `/api` and `/health` to the API, so no CORS configuration is needed. In development, Vite's dev server plays the same role.
- nginx re-resolves the `api` host name through Docker's DNS every 10 s, so a recreated API container does not cause `502`s.
- The API applies EF Core migrations and seeds demo data on startup (`Database:MigrateOnStartup`, `Database:SeedOnStartup`).
- The worker is a separate process with its own image. A slow or crashing e-mail job cannot affect checkout.

## 2. Layers and project dependencies

```mermaid
flowchart TD
    Api[ShopFlow.Api<br/>controllers, middleware, auth, rate limiting]
    Infra[ShopFlow.Infrastructure<br/>EF Core, Identity, JWT, Redis, outbox, payments, SQL reports]
    App[ShopFlow.Application<br/>use-case services, DTOs, validators, interfaces]
    Domain[ShopFlow.Domain<br/>entities, value objects, state machine]
    Contracts[ShopFlow.Contracts<br/>integration events]
    Worker[ShopFlow.Worker<br/>order confirmation consumer]

    Api --> Infra
    Api --> App
    Infra --> App
    App --> Domain
    App --> Contracts
    Worker --> Contracts
```

| Project | Responsibility | May depend on |
|---|---|---|
| `ShopFlow.Domain` | Business objects and rules: `Product`, `Cart`, `Order` (state machine), `Payment`, `CardNumber` (Luhn). Rule violations throw `DomainException`. | nothing |
| `ShopFlow.Application` | One service per use-case area (`ProductService`, `CartService`, `OrderService`, `ReportService`...), DTOs and mapping extension methods, FluentValidation validators, and the **ports** it needs: `IAppDbContext`, `IPaymentProvider`, `ICacheService`, `IOutbox`, `ICurrentUser`, `IReportQueries`, `IOrderNumberGenerator`. | Domain, Contracts, EF Core abstractions (no provider) |
| `ShopFlow.Infrastructure` | The **adapters**: `AppDbContext` + configurations + migrations, Identity and `JwtTokenGenerator`, `RedisCacheService`, `EfOutbox` + `OutboxPublisher`, `FakePaymentProvider`, `SqlReportQueries`, seeding. | Application |
| `ShopFlow.Api` | HTTP: controllers (no business logic, no `try/catch`), `GlobalExceptionHandler`, authentication/authorization, rate limiting, OpenAPI. Composition root (`Program.cs`). | Application, Infrastructure |
| `ShopFlow.Contracts` | Messages shared between processes (`OrderPlaced`, exchange names). | nothing |
| `ShopFlow.Worker` | Consumes `order.placed` and "sends" the confirmation e-mail (console). | Contracts |

The dependency rule is enforced by architecture tests (`tests/ShopFlow.Domain.Tests/Architecture`, `tests/ShopFlow.Application.Tests/Architecture`): for example, Domain must not reference any other project or package, and Application must not reference Npgsql, ASP.NET Core or Infrastructure.

*Application uses EF Core directly through `IAppDbContext`* (decision #5). `DbContext` already implements the Unit of Work and Repository patterns, so an extra repository layer would only add indirection. The database provider (Npgsql) stays in Infrastructure, and PostgreSQL-specific SQL lives behind `IReportQueries`.

## 3. Domain model

```mermaid
erDiagram
    CATEGORY ||--o{ CATEGORY : "parent of"
    CATEGORY ||--o{ PRODUCT : contains
    USER ||--o| CART : has
    CART ||--o{ CART_ITEM : contains
    PRODUCT ||--o{ CART_ITEM : "referenced by"
    USER ||--o{ ADDRESS : owns
    USER ||--o{ ORDER : places
    ORDER ||--|{ ORDER_ITEM : contains
    ORDER ||--o{ PAYMENT : "paid by"
    USER ||--o{ REFRESH_TOKEN : has
    PRODUCT ||--o{ REVIEW : "rated in"
    USER ||--o{ REVIEW : writes
    USER ||--o{ FAVORITE : saves
    PRODUCT ||--o{ FAVORITE : "saved as"

    PRODUCT {
        uuid id
        string slug UK
        string brand "nullable, indexed"
        decimal price "numeric(18,2), >= 0"
        decimal list_price "nullable, > price (discount)"
        int stock_quantity ">= 0"
        bool is_active
        uint xmin "concurrency token"
    }
    ORDER {
        uuid id
        string order_number UK "SF-yyyyMMdd-NNNNNN"
        string status
        decimal total_amount
        string idempotency_key "unique per user"
        owned shipping_address "copy of the address"
        uint xmin "concurrency token"
    }
    ORDER_ITEM {
        string product_name "snapshot"
        decimal unit_price "snapshot"
        int quantity
        decimal line_total
    }
    REVIEW {
        uuid product_id "unique with user_id"
        uuid user_id
        int rating "1-5 (CHECK)"
        string author_name "Ada L."
        string comment
    }
    FAVORITE {
        uuid user_id "unique with product_id"
        uuid product_id
    }
    PAYMENT {
        decimal amount
        string status
        string card_last4 "never the full number"
        string provider_transaction_id
    }
```

- **Aggregates:** `Cart` owns its `CartItem`s and `Order` owns its `OrderItem`s; items are changed only through the root (`cart.AddItem`, `Order.Create`).
- **Encapsulation:** every setter is private. `Product.DecreaseStock` rejects a quantity larger than the stock, and `Product.ChangePrice` rejects negative prices. The database repeats the most important rules as `CHECK` constraints.
- **Reviews** belong to a product and a user. Who may review (buyers only, once) needs orders, so the application layer (`ReviewService`) decides it; the `Review` entity guards its own data (rating 1–5, required comment). Ratings shown on products are computed with a subquery, never stored on `products` (see README, *Smaller decisions*).
- **Users** live in Infrastructure (`ApplicationUser : IdentityUser<Guid>`); the Domain knows a user only as a `Guid UserId`.

## 4. Order state machine

```mermaid
stateDiagram-v2
    [*] --> Pending: Order.Create (stock reserved)
    Pending --> Paid: MarkAsPaid (payment succeeded)
    Pending --> Cancelled: Cancel (payment failed / customer)
    Paid --> Shipped: Ship (admin)
    Paid --> Refunded: Refund (customer cancels)
    Shipped --> Delivered: Deliver (admin)
    Delivered --> [*]
    Cancelled --> [*]
    Refunded --> [*]
```

`Order` keeps the allowed transitions in a dictionary. Every transition method calls `TransitionTo`, which throws `DomainException` for anything else (for example `Shipped → Cancelled`); the API turns that into `409 Conflict`. Cancelling or refunding returns the reserved stock.

## 5. Checkout: `POST /api/orders`

```mermaid
sequenceDiagram
    autonumber
    participant C as Browser
    participant A as OrdersController
    participant S as OrderService
    participant DB as PostgreSQL
    participant P as IPaymentProvider
    participant R as Redis

    C->>A: POST /api/orders + Idempotency-Key + JWT
    A->>S: CreateOrderAsync(request, key)
    S->>DB: order with (user, key) exists?
    alt replay
        DB-->>S: existing order
        S-->>A: IsReplay = true
        A-->>C: 200 + Idempotent-Replayed: true
    else new
        S->>DB: BEGIN
        S->>DB: load cart + products (with xmin)
        Note over S: product.DecreaseStock(qty)<br/>Order.Create (price snapshots)<br/>cart.Clear()
        S->>DB: UPDATE products ... WHERE xmin = @read<br/>INSERT order, items · DELETE cart items
        alt another checkout changed a product first
            DB-->>S: 0 rows → DbUpdateConcurrencyException
            Note over S: clear tracker, re-read, retry (max 3) → else 409
        end
        S->>DB: COMMIT (order is Pending)
        S->>R: INCR catalog:version
        S->>P: ChargeAsync (outside the transaction)
        alt payment succeeded
            S->>DB: order Paid + payment Succeeded + outbox row (one transaction)
        else payment failed
            S->>DB: order Cancelled + stock and cart restored
        end
        S-->>A: OrderDto
        A-->>C: 201 Created + Location
    end
```

Error paths are not handled in the controller. The service throws `ValidationException` (400), `NotFoundException` (404), `ConflictException` or `DomainException` (409), and `GlobalExceptionHandler` writes the matching `ProblemDetails`.

## 6. Messaging: transactional outbox

```mermaid
sequenceDiagram
    participant S as OrderService
    participant DB as PostgreSQL
    participant O as OutboxPublisher (API)
    participant MQ as RabbitMQ
    participant W as Worker

    S->>DB: UPDATE orders SET status='Paid' + INSERT outbox_messages (same transaction)
    loop every 2 s
        O->>DB: SELECT ... WHERE processed_at IS NULL FOR UPDATE SKIP LOCKED
        O->>MQ: publish order.placed to exchange shopflow.events (publisher confirms)
        MQ-->>O: ack
        O->>DB: SET processed_at = now()
    end
    MQ->>W: queue shopflow.order-confirmation
    W->>W: render e-mail, log to console
    W-->>MQ: ack (malformed message → dead-letter queue)
```

- If RabbitMQ is down, rows simply wait in `outbox_messages`; nothing is lost (at-least-once delivery).
- `SKIP LOCKED` lets several API instances publish in parallel without sending the same row twice.
- The event carries everything the worker needs (customer e-mail, name, lines), so the worker does not need access to the shop database.

## 7. Cross-cutting concerns

| Concern | Where | How |
|---|---|---|
| Errors | `Api/Middleware/GlobalExceptionHandler.cs` | Exception type → status code → RFC 7807 `ProblemDetails`; 5xx details are logged, never returned. Model-binding errors use the same camelCase keys (`Api/Extensions/ServiceCollectionExtensions.cs`). |
| Authentication | `Infrastructure/Identity` | Identity (password hashing, lockout) + JWT bearer (HMAC-SHA256, 15 min). Refresh tokens: random 256 bit, stored as SHA-256 hash, rotated, reuse revokes the family. |
| Authorization | Controllers | `[Authorize]` for customers, `[Authorize(Roles = "Admin")]` for `/api/admin/*`. Ownership is checked in queries (`WHERE user_id = @me`), so a foreign record returns 404. |
| Validation | `Application/*/…Validators.cs` | FluentValidation, called explicitly by services (`ValidateAndThrowAsync`). |
| Caching | `Application/Catalog/CatalogCache.cs`, `Infrastructure/Caching` | Versioned keys, 5 min TTL, `INCR` after writes; Redis errors are cache misses. |
| Rate limiting | `Api/RateLimiting` | Fixed window per IP on login (5/min by default), `429` + `Retry-After`. |
| Time | everywhere | `TimeProvider` is injected; all timestamps are UTC. |
| Logging | Serilog | Console + rolling file; request logging shows the final status code. Card numbers are never logged. |
| Health | `/health` | PostgreSQL (unhealthy → 503) and Redis (unhealthy → `Degraded`, still 200). |

## 8. Frontend structure

```
web/src
├── api/          client.ts (fetch wrapper, single-flight token refresh), endpoints.ts, tokenStore.ts
├── features/     catalog, cart, checkout, orders, reviews, favorites, account, auth, admin
├── components/   shared UI: layout/ (header, search box, mega menu, mobile drawer, footer), Icons,
│                 StarRating, Price, Toast, Skeleton, QuantityStepper, Pagination, States...
├── hooks/        useDebouncedValue, useClickOutside, usePageTitle
├── lib/          formatting, Luhn, query keys, error messages
├── routes/       router.tsx (guards, lazy admin routes)
└── types/        API types (no `any`)
```

- **Server state** lives in TanStack Query (`lib/queryKeys.ts` centralises cache keys and invalidation). Global client state is the session (`AuthContext`) plus short-lived toast notifications (`ToastProvider`); recently viewed products are kept in `localStorage` through `useSyncExternalStore`.
- **Catalog filters live in the URL** (`features/catalog/productFilters.ts` parses and writes them, with unit tests), so every filtered list can be bookmarked and the back button works.
- **Favorites** use an optimistic update: the heart changes at once and is rolled back if the request fails.
- **Tokens:** the access token is kept in memory and the refresh token in `localStorage`. A `401` triggers one shared refresh call, then the request is retried.
- **Forms:** React Hook Form + Zod schemas mirror the server rules (Luhn, postal code). Server-side field errors are mapped back onto the form fields.
- Admin pages are lazy-loaded, so customers never download admin code or the chart library.
