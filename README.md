# ShopFlow

A full-stack e-commerce and order management platform: product catalog, cart, stock reservation, idempotent checkout with payments, and an admin back office, built with .NET 10, PostgreSQL and React.

<!-- Replace OWNER with your GitHub user name after pushing the repository. -->
[![CI](https://github.com/OWNER/shopflow/actions/workflows/ci.yml/badge.svg)](https://github.com/OWNER/shopflow/actions/workflows/ci.yml)
![.NET 10](https://img.shields.io/badge/.NET-10-512BD4)
![React 19](https://img.shields.io/badge/React-19-61DAFB)
![License: MIT](https://img.shields.io/badge/license-MIT-green)

![Demo: browse, add to cart, pay and manage the order as admin](docs/images/demo.gif)

| Home | Catalog | Product |
|---|---|---|
| ![Home page with offers, category tiles and product rows](docs/images/home.png) | ![Product list with sidebar filters](docs/images/products.png) | ![Product page with buy box](docs/images/product-detail.png) |

| Reviews | Checkout | Order |
|---|---|---|
| ![Rating summary and customer reviews](docs/images/reviews.png) | ![Checkout with steps, address and fake card](docs/images/checkout.png) | ![Order confirmation with status timeline](docs/images/order.png) |

| Admin dashboard | Admin orders | Mobile |
|---|---|---|
| ![Sales dashboard](docs/images/admin-dashboard.png) | ![Order management](docs/images/admin-orders.png) | ![Mobile product list](docs/images/mobile-products.png) |

More: [cart](docs/images/cart.png) · [admin products](docs/images/admin-products.png). Product photos are public domain (CC0 / Public Domain Mark), see [docs/IMAGE_CREDITS.md](docs/IMAGE_CREDITS.md); brands are fictional.

---

## Features

**Customers**
- Storefront in the style of large marketplaces: header search with live suggestions, category mega menu, hero carousel, deal / top-rated / new-arrival rows, recently viewed products, mobile drawer menu. 40 demo products with real photos.
- Product catalog with text search (name, description, brand), category filter (including sub-categories), brand facets with counts, price range, minimum star rating, in-stock and on-sale filters, sorting (newest, rating, biggest discount, price, name) and pagination. Filters live in the URL and show as removable chips.
- Product page: image zoom, discount and savings, delivery estimate, quantity stepper, *Buy now*, similar products.
- **Reviews and ratings:** 1–5 stars with a star distribution; only customers who bought the product can review it, once.
- **Favorites** (wish list) with a heart on every product card; *save for later* from the cart.
- **Discounts:** an optional original price (`ListPrice`) shows a strike-through price and a `-20%` badge; the cart totals what you save.
- Cart with live totals at current prices; unavailable items are flagged.
- Account area: orders, favorites and an address book (add, edit, delete).
- Checkout: stock is reserved in one database transaction, the card is charged, the order is paid or cancelled.
- Order history with a status timeline; cancellation (a paid order is refunded and the stock returns).
- JWT sign-in with silent token refresh.

**Admins**
- Product management: create, edit, adjust stock, deactivate (soft delete).
- Order management: filter by status, ship, deliver.
- Dashboard: revenue, order count and average order, daily revenue chart (7/30/90 days, also as a table), best sellers, low-stock alerts.

**Under the hood**
- Optimistic concurrency on stock (PostgreSQL `xmin`) with up to 3 retries: the last unit cannot be sold twice.
- Mandatory `Idempotency-Key` on checkout: a retried request never creates a second order.
- Order state machine enforced in the domain model (invalid transitions → `409 Conflict`).
- Price snapshots: past orders keep the name and price they were bought at.
- Redis cache for catalog reads with version-based invalidation.
- Transactional outbox → RabbitMQ → a separate worker sends the order confirmation e-mail (logged to the console).
- Raw SQL sales reports (`date_trunc`, `generate_series`, `GROUP BY`) with supporting indexes.
- Login rate limiting (per IP) and account lockout; refresh-token rotation with reuse detection.
- RFC 7807 `ProblemDetails` for every error, with camelCase field errors.
- Card numbers are validated with the Luhn algorithm and **never stored or logged**: only the last 4 digits are kept (an integration test scans every text column to prove it).

## Tech Stack

| Area | Technology |
|---|---|
| Backend | .NET 10, ASP.NET Core Web API (controllers), Entity Framework Core 10 + Npgsql |
| Database | PostgreSQL 17 (snake_case schema, migrations, check constraints) |
| Cache | Redis 8 (StackExchange.Redis) |
| Messaging | RabbitMQ 4 (RabbitMQ.Client 7), transactional outbox, .NET Worker Service |
| Auth | ASP.NET Core Identity + JWT bearer (access 15 min, refresh 7 days, rotated) |
| Validation / logging / docs | FluentValidation, Serilog, OpenAPI + Scalar |
| Frontend | React 19, TypeScript, Vite, React Router, TanStack Query, React Hook Form + Zod, Tailwind CSS 4, Recharts |
| Tests | xUnit v3, Shouldly, NSubstitute, WebApplicationFactory, Testcontainers (PostgreSQL, Redis, RabbitMQ), Vitest + React Testing Library |
| DevOps | Docker, Docker Compose, nginx, GitHub Actions |

## Architecture

Clean Architecture: dependencies point inwards, and the inner layers know nothing about the web, the database driver or Redis.

```
┌──────────────────────────────────────────────────────────────┐
│ ShopFlow.Api            controllers, middleware, auth, DI     │
├──────────────────────────────────────────────────────────────┤
│ ShopFlow.Infrastructure EF Core, Identity/JWT, Redis,         │
│                         RabbitMQ outbox, payments, SQL reports│
├──────────────────────────────────────────────────────────────┤
│ ShopFlow.Application    use-case services, DTOs, validators,  │
│                         interfaces (IAppDbContext, ICache...) │
├──────────────────────────────────────────────────────────────┤
│ ShopFlow.Domain         entities, state machine, rules        │
└──────────────────────────────────────────────────────────────┘
  ShopFlow.Contracts  integration events (no dependencies), shared with
  ShopFlow.Worker     the order-confirmation consumer (separate process)
```

- **Domain** is plain C#: `Product.DecreaseStock`, `Cart.AddItem`, `Order.Ship`... An invalid state cannot be created; rule violations throw `DomainException`.
- **Application** contains one service per use case (`OrderService`, `CartService`...) and declares what it needs from the outside world as interfaces (`IPaymentProvider`, `ICacheService`, `IOutbox`, `ICurrentUser`, `IReportQueries`).
- **Infrastructure** implements those interfaces.
- **Api** is thin: a controller calls one service method and returns the HTTP result. There is no `try/catch` in controllers; a global `IExceptionHandler` maps exceptions to status codes.
- Architecture tests (`tests/*/Architecture`) fail the build if a layer references an outer one.

```
Browser ─► nginx (web) ─► /api ─► ShopFlow.Api ─► PostgreSQL
                                     │   └──────► Redis (catalog cache)
                                     └─ outbox ─► RabbitMQ ─► ShopFlow.Worker (e-mail)
```

Details, request flow and diagrams: [docs/architecture.md](docs/architecture.md).

## Key Technical Decisions

### 1. Two customers, one item left: optimistic concurrency
`Product.Version` is mapped to PostgreSQL's `xmin` system column. EF Core adds `WHERE xmin = <value read>` to every `UPDATE products`, so if another checkout changed the product after we read it, zero rows match and EF throws `DbUpdateConcurrencyException`. `ConcurrencyRetry` clears the change tracker, re-reads fresh stock and tries again (max 3 attempts); then it returns `409 Conflict`. A `CHECK (stock_quantity >= 0)` constraint is the last line of defense.

*Why not pessimistic locking (`SELECT ... FOR UPDATE`)?* Conflicts are rare (only for the same product at the same moment), so not taking locks keeps the normal path fast. **Proof:** `OrderConcurrencyTests` fires 10 parallel checkouts at a product with stock 1 against real PostgreSQL; exactly one gets `201`, nine get `409`, and stock ends at 0.

### 2. Idempotent checkout
`POST /api/orders` requires an `Idempotency-Key` header (`400` without it). The first request creates the order (`201`); a repeat with the same key returns the same order (`200` + `Idempotent-Replayed: true`). Two simultaneous requests with the same key are settled by a unique index on `(user_id, idempotency_key)`: the loser catches the violation and returns the winner's order. The key is unique **per user**, so guessing someone else's key reveals nothing. The frontend creates the key when the checkout page opens, so a double click or a network retry is harmless.

### 3. One transaction for stock, payment outside it
Stock decrease, order creation (with price snapshots) and cart clearing commit together or not at all. The card is charged **after** the commit, because a remote call must not hold row locks and a charge cannot be rolled back. If the payment fails, the order becomes `Cancelled` and stock and cart are restored, so the customer can simply retry.

### 4. Order state machine in the domain
`Order` holds an explicit transition table (`Pending → Paid → Shipped → Delivered`, `Pending → Cancelled`, `Paid → Refunded`). Status has a private setter, and every transition goes through a method (`MarkAsPaid`, `Ship`...). An invalid transition throws `DomainException`, which the API returns as `409`.

### 5. Price snapshots
`OrderItem` copies `ProductName` and `UnitPrice` at checkout, and the shipping address is copied into the order as an owned type. Changing a price or an address later never rewrites history. The cart, by contrast, stores no prices: it always shows the current price.

### 6. Transactional outbox instead of "save, then publish"
Publishing to RabbitMQ right after `SaveChanges` is a *dual write*: if the broker is down or the process crashes in between, the event is lost. Instead, the `OrderPlaced` event is inserted into `outbox_messages` **in the same transaction** that marks the order `Paid`. A background publisher reads pending rows with `FOR UPDATE SKIP LOCKED` (safe with several API instances), publishes with publisher confirms, and marks a row only after the broker acknowledges it. Delivery is at-least-once; this was verified by stopping RabbitMQ, placing an order, and watching it arrive after restart.

### 7. Cache invalidation by version, not by key
Cached catalog keys contain a version number: `catalog:v42:product:clean-code`. Any product change (admin edit, checkout stock change, cancellation) runs `INCR catalog:version`, which invalidates every list page, filter combination and detail entry in one atomic O(1) step, without having to know which keys exist. Old entries expire by TTL (5 min). The version is read before the database and bumped after the commit, so a concurrent reader cannot store stale data under the new version. Redis is an accelerator, not a source of truth: a Redis failure is logged as a cache miss and `/health` reports `Degraded`.

### 8. Indexes, and why each exists
| Index | Query it serves |
|---|---|
| `products (slug)` unique, `categories (slug)` unique | Product/category detail by slug; also enforces uniqueness |
| `products (category_id)` | Category filter (and the foreign key) |
| `products (is_active, created_at)` | Storefront default "newest first" listing of active products |
| `orders (user_id, created_at)` | "My orders": `WHERE user_id = @me ORDER BY created_at DESC` is read in index order, no sort step |
| `orders (status, created_at)` | Admin list with `?status=` filter plus date ordering; the equality column comes first |
| `orders (paid_at) WHERE paid_at IS NOT NULL` | Sales report date range; a partial index skips unpaid orders and stays small |
| `orders (user_id, idempotency_key)` unique | Idempotency lookup and race protection |
| `outbox_messages (occurred_at) WHERE processed_at IS NULL` | The publisher only scans pending events |

### 9. Why no MediatR, AutoMapper or FluentAssertions?
Their recent versions moved to commercial licenses. More importantly, the project does not need them: a use case is a plain service method that is easy to follow with "Go to definition", and mapping is a few explicit extension methods (`ProductMappings.ToDto()`) that the compiler checks and a debugger can step through. Assertions use Shouldly instead.

### 10. Smaller decisions
- **Errors as exceptions plus one global handler**, not a `Result<T>` type: controllers stay free of `try/catch`, and every error becomes a `ProblemDetails`.
- **Another user's order returns 404, not 403**, so the API does not reveal that the record exists.
- **Refresh tokens:** only a SHA-256 hash is stored; tokens rotate on every use; presenting an already-rotated token revokes the user's whole token family (likely theft). The access token lives in memory in the browser; the refresh token is in `localStorage` (see Roadmap).
- **Time:** `DateTime.Now` is never used; `TimeProvider` is injected and every timestamp is UTC.
- **IDs** are UUID v7 (time-ordered: no index fragmentation, generated in memory).
- **Money** is always `decimal`, stored as `numeric(18,2)`.
- **Ratings are computed, not stored.** A product's average and review count come from a correlated subquery over `reviews` in the same SQL statement. A denormalised `rating` column on `products` would have to be updated in the same transaction as every review, which would also bump the product's `xmin` and make checkouts of that product retry for no reason. The cached catalog keeps reads cheap; a new review invalidates the cache.
- **Only buyers can review**, checked against paid, shipped or delivered orders; a unique `(product_id, user_id)` index stops a second review even when two requests race.
- **Discounts are a domain rule:** `ListPrice` must be higher than `Price` (or empty), enforced by `Product.ChangePrice`, the validator and a database check constraint.

The full decision log (89 entries, with alternatives considered) is in [docs/PROGRESS.md](docs/PROGRESS.md#kararlar) (Turkish).

## Getting Started

**Requirements:** Docker Desktop (or Docker Engine + Compose v2).

```bash
git clone https://github.com/OWNER/shopflow.git
cd shopflow
cp .env.example .env          # local-only secrets: DB password, JWT key, demo passwords
docker compose up --build
```

On first start the API applies the migrations and seeds 14 categories, 40 products and two users.

| URL | What |
|---|---|
| http://localhost:3000 | Web shop (nginx serving the React build, proxying `/api`) |
| http://localhost:8080/scalar | Interactive API reference (Scalar) |
| http://localhost:8080/health | Health check: PostgreSQL + Redis |
| http://localhost:15672 | RabbitMQ management UI (credentials from `.env`) |

**Demo accounts** (passwords come from `.env`):

| Role | Email | Password |
|---|---|---|
| Customer | `customer@shopflow.local` | `Customer123!` |
| Admin | `admin@shopflow.local` | `Admin12345!` |

**Fake cards** (any future expiry date, any 3-digit CVV):

| Card number | Result |
|---|---|
| `4111 1111 1111 1111` | Payment succeeds |
| `4000 0000 0000 0002` | Declined: insufficient funds (order is cancelled, cart restored) |
| Fails the Luhn check, e.g. `4111 1111 1111 1112` | `400 Bad Request` |

See the confirmation e-mail the worker "sends" after a successful order:

```bash
docker compose logs -f worker
```

### Running without Docker (development)
```bash
docker compose up -d postgres redis rabbitmq
cd src/ShopFlow.Api
dotnet user-secrets set "Jwt:SigningKey" "a-local-signing-key-of-at-least-32-chars"
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Database=shopflow;Username=shopflow;Password=change-me-local-dev"
dotnet user-secrets set "RabbitMq:UserName" "shopflow"
dotnet user-secrets set "RabbitMq:Password" "change-me-local-dev"
dotnet user-secrets set "Seed:AdminPassword" "Admin12345!"
dotnet user-secrets set "Seed:CustomerPassword" "Customer123!"
dotnet run                                  # http://localhost:5080
cd ../../web && npm install && npm run dev  # http://localhost:5173 (proxies /api)
```

## Running Tests

```bash
dotnet test --solution ShopFlow.sln   # all backend tests (Docker must be running)
cd web && npm test                    # frontend tests
```

| Project | What it covers | Count |
|---|---|---|
| `ShopFlow.Domain.Tests` | Stock and price rules (incl. list price), cart merging, the order state machine (every valid and invalid transition), reviews, favorites, Luhn, architecture rules | 111 |
| `ShopFlow.Application.Tests` | Services on EF Core in-memory with NSubstitute mocks: failed payment restores stock, idempotent replays, cache invalidation, outbox, catalog filters and sorts, review eligibility, favorites, validators | 150 |
| `ShopFlow.Api.IntegrationTests` | Real HTTP against the API with **Testcontainers** (PostgreSQL, Redis, RabbitMQ): end-to-end checkout, 10-way concurrency race, 401/403/404 rules, rate limiting, reports, outbox → RabbitMQ, card data never stored, buyers-only reviews, favorites, brand/rating filters, every seeded image file exists | 73 |
| `ShopFlow.Worker.Tests` | Confirmation e-mail rendering | 2 |
| `web` (Vitest + RTL) | API client token refresh (single-flight), URL ↔ filter parsing, product card (discount, guest redirect, add to cart), review form, Luhn, address form, order timeline, pagination | 48 |

Test names follow `Method_Condition_ExpectedResult`, e.g. `DecreaseStock_WhenQuantityExceedsStock_ThrowsDomainException`. CI (GitHub Actions) runs build, all tests, lint and the frontend build on every push and pull request.

To refresh the screenshots and the demo GIF against a running stack: `cd web && npm run screenshots` (uses an installed Edge or Chrome; the GIF needs `ffmpeg`).

## API Documentation

The OpenAPI document is at `/openapi/v1.json`, and an interactive reference (Scalar) is at **http://localhost:8080/scalar**. Paste the `accessToken` from `POST /api/auth/login` into its bearer authentication field to call protected endpoints.

| Area | Endpoints |
|---|---|
| Auth | `POST /api/auth/register`, `/login` (rate limited), `/refresh`; `GET /api/auth/me` |
| Catalog | `GET /api/categories`, `GET /api/products?search=&categoryId=&minPrice=&maxPrice=&brand=&brand=&minRating=&inStock=&onSale=&sort=&page=&pageSize=`, `GET /api/products/{slug}`, `GET /api/brands?categoryId=&search=` |
| Reviews | `GET /api/products/{slug}/reviews?sort=newest\|highest\|lowest&page=`, `GET .../reviews/eligibility`, `POST .../reviews` (buyers only, once) |
| Favorites | `GET /api/favorites`, `GET /api/favorites/ids`, `PUT/DELETE /api/favorites/{productId}` (idempotent) |
| Cart | `GET/DELETE /api/cart`, `POST /api/cart/items`, `PUT/DELETE /api/cart/items/{productId}` |
| Addresses | `GET/POST /api/addresses`, `PUT/DELETE /api/addresses/{id}` |
| Orders | `POST /api/orders` (header `Idempotency-Key`), `GET /api/orders`, `GET /api/orders/{id}`, `POST /api/orders/{id}/cancel` |
| Admin | `/api/admin/products` (CRUD, `PATCH .../stock`), `/api/admin/orders` (`?status=`, `/ship`, `/deliver`), `/api/admin/reports/sales|top-products|low-stock` |
| System | `GET /health` |

Status codes: `200` read/update · `201` + `Location` create · `204` delete · `400` validation (field errors) · `401` not signed in · `403` wrong role · `404` missing or not yours · `409` business rule (stock, invalid transition, concurrency) · `429` too many logins · `500` unexpected (details only in the log).

## AI-Assisted Development

This project was built with **Claude Code** (an AI coding agent) working from a detailed specification ([CLAUDE.md](CLAUDE.md)): the architecture, business rules, HTTP contract and test strategy were written up front, and the agent implemented them phase by phase on feature branches.

**How AI output was kept honest**
- **Specification first.** Business rules (decimal money, price snapshots, 404 instead of 403, never storing card numbers) were fixed in writing before any code, so generated code could be checked against them.
- **Tests as the referee.** No phase was merged with a failing test. The riskiest claims are tested against real infrastructure, not mocks: the concurrency race, idempotency, the outbox and card-data storage run on real PostgreSQL, Redis and RabbitMQ via Testcontainers.
- **Strict compiler.** `TreatWarningsAsErrors`, nullable reference types and the recommended .NET analyzers are on everywhere, so a whole class of plausible-looking mistakes does not compile.
- **Manual verification.** Each milestone was run end to end with `docker compose up --build`, including failure drills (RabbitMQ stopped mid-order, the API container recreated, the login limit hit).
- **Self-review and a decision log.** Every non-obvious choice is recorded with its alternatives in [docs/PROGRESS.md](docs/PROGRESS.md), together with 23 problems found along the way and how they were fixed.

**Examples where the first AI-generated version was wrong**
1. **A new cart line was saved as an UPDATE.** The entities generate their own UUIDs in memory. EF Core, by default, assumes a key that already has a value belongs to an existing row, so adding an item to a cart produced `UPDATE cart_items ...` and failed with a concurrency exception. The cart tests caught it; the fix was `ValueGeneratedNever()` on every entity ID.
2. **A culture-dependent format that would crash in production.** The confirmation e-mail first formatted prices with the `tr-TR` culture. The app runs with `InvariantGlobalization` (no culture data in the container), so this threw `CultureNotFoundException`. A unit test caught it before it ever ran in Docker; the e-mail now uses an invariant format.
3. **nginx kept sending traffic to a dead container.** `proxy_pass http://api:8080` resolves the host name once at startup, so after the API container was recreated the shop returned `502`. Found during a Docker run; fixed with Docker's DNS resolver and a variable upstream that is re-resolved every 10 seconds.
4. **The log contradicted the response.** The request-logging middleware was registered inside the exception handler, so a `404` sent to the client was logged as `500`. Fixed by reordering the pipeline, which is now documented in code.
5. **Validation keys were inconsistent.** FluentValidation errors were camelCase, but ASP.NET model-binding errors were PascalCase (`Card.CardHolderName`). A manual smoke test spotted it; a regression test and a custom `InvalidModelStateResponseFactory` fixed it.
6. **A refactoring silently emptied a list.** While building the product page, a variable was renamed with a search-and-replace, which turned `items.filter((item) => item.id !== product.id)` into `item.id !== item.id`: always false, so the "Similar products" row disappeared without any error. Type-checking, lint and the unit tests all passed; a screenshot review of the running app caught it. The same review found a broken photo (the slug of "Chef's Knife" is `chef-s-knife`), which is now guarded by an integration test that checks every seeded image file exists.

## Roadmap

- [ ] **iyzico sandbox payment provider** (`IyzicoPaymentProvider` behind the existing `IPaymentProvider` interface). Needs a merchant account.
- [ ] **Live demo deployment** on a free hosting tier. Needs an account.
- [ ] Refresh token in an `httpOnly` cookie (with CSRF protection) instead of `localStorage`.
- [ ] Idempotent message consumer (store processed message IDs) so a redelivered event cannot send two e-mails.
- [ ] Compare the request body on idempotent replays and reject a different payload with the same key (`422`).
- [ ] Payment reconciliation: a job that resolves orders left `Pending` if the process stops between commit and charge.
- [ ] PostgreSQL full-text search or `pg_trgm` index for product search (currently `ILIKE`).
- [ ] Migration bundle in the deployment pipeline instead of migrating on startup.
- [ ] Time-zone aware reports (days are UTC today).
- [ ] Product image upload and multiple images per product; coupons; review moderation and "was this helpful?" votes.

## License

[MIT](LICENSE)
