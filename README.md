<div align="center">

# ShopFlow

**A full-stack e-commerce and order management platform built with .NET 10, PostgreSQL and React.**

Product catalog · cart · stock reservation · idempotent checkout with payments · reviews · admin back office

[![CI](https://github.com/KadirCakay/shopflow/actions/workflows/ci.yml/badge.svg)](https://github.com/KadirCakay/shopflow/actions/workflows/ci.yml)
![.NET 10](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet)
![PostgreSQL 17](https://img.shields.io/badge/PostgreSQL-17-4169E1?logo=postgresql&logoColor=white)
![React 19](https://img.shields.io/badge/React-19-61DAFB?logo=react&logoColor=black)
![TypeScript](https://img.shields.io/badge/TypeScript-6-3178C6?logo=typescript&logoColor=white)
![Docker](https://img.shields.io/badge/Docker-Compose-2496ED?logo=docker&logoColor=white)
[![License: MIT](https://img.shields.io/badge/license-MIT-green)](LICENSE)

![Demo: browse, add to cart, pay and manage the order as admin](docs/images/demo.gif)

</div>

## Table of Contents

- [Overview](#overview)
- [Screenshots](#screenshots)
- [Features](#features)
- [Tech Stack](#tech-stack)
- [Architecture](#architecture)
- [Key Technical Decisions](#key-technical-decisions)
- [Getting Started](#getting-started)
- [Running Tests](#running-tests)
- [API Documentation](#api-documentation)
- [Project Structure](#project-structure)
- [AI-Assisted Development](#ai-assisted-development)
- [Roadmap](#roadmap)
- [License](#license)

## Overview

ShopFlow is an online store with everything around a purchase: a searchable catalog, a cart, checkout with payments, order tracking and an admin panel for products, orders and sales reports.

The focus is on **correctness under real-world conditions**, not on the number of features:

- **The last item cannot be sold twice.** Optimistic concurrency on stock is proven by a test that fires 10 parallel checkouts at a product with one unit left.
- **A retried checkout never creates a second order** (`Idempotency-Key`).
- **Orders follow a strict state machine.** Invalid transitions are rejected by the domain model.
- **Events are never lost between the database and the message broker** (transactional outbox).
- **Card numbers are never stored or logged.** A test scans every text column to prove it.

The whole system (API, worker, web, PostgreSQL, Redis, RabbitMQ) starts with a single `docker compose up`.

## Screenshots

| Home | Catalog | Product |
|---|---|---|
| ![Home page with offers, category tiles and product rows](docs/images/home.png) | ![Product list with sidebar filters](docs/images/products.png) | ![Product page with buy box](docs/images/product-detail.png) |

| Reviews | Checkout | Order |
|---|---|---|
| ![Rating summary and customer reviews](docs/images/reviews.png) | ![Checkout with steps, address and test card](docs/images/checkout.png) | ![Order confirmation with status timeline](docs/images/order.png) |

| Admin dashboard | Admin orders | Mobile |
|---|---|---|
| ![Sales dashboard](docs/images/admin-dashboard.png) | ![Order management](docs/images/admin-orders.png) | ![Mobile product list](docs/images/mobile-products.png) |

More: [cart](docs/images/cart.png) · [admin products](docs/images/admin-products.png)

## Features

### For customers
- **Storefront:**
  - Header search with live suggestions and a category mega menu.
  - Home page with a hero carousel and rows of deals, top-rated products, new arrivals and recently viewed items.
  - Fully responsive, with a drawer menu on mobile.
- **Catalog:**
  - Text search across product name, description and brand.
  - Category tree filter.
  - Brand facets with counts.
  - Price range, minimum rating, in-stock and on-sale filters.
  - Sorting by newest, rating, discount, price or name, and pagination.
  - Filters live in the URL, so links are shareable and the back button works.
- **Product page:**
  - Image zoom and discount badge, with the amount saved.
  - Delivery estimate, quantity stepper, *Buy now* and similar products.
- **Reviews and ratings:**
  - 1–5 stars with a rating distribution.
  - Only customers who bought the product can review it, and only once.
- **Favorites:** a heart button on every product card, with instant UI feedback (optimistic updates). *Save for later* from the cart.
- **Cart:** live totals at current prices, total savings, and a warning when an item becomes unavailable.
- **Checkout:**
  - Address book.
  - Card payment through a pluggable payment provider (test cards below).
  - The order confirmation e-mail is sent by a background worker.
- **Orders:**
  - Order history with a status timeline.
  - Cancellation: a paid order is refunded and its stock is returned.
- **Accounts:** registration and sign-in with JWT, and silent token refresh.

### For administrators
- **Products:** create, edit, set stock, set discounts and deactivate (soft delete).
- **Orders:** filter by status, ship and deliver.
- **Dashboard:**
  - Revenue, order count and average order value.
  - A daily revenue chart for 7, 30 or 90 days, also available as a table.
  - Best sellers and low-stock alerts.

### Under the hood
- Optimistic concurrency on stock using PostgreSQL `xmin`, with up to 3 retries.
- A mandatory `Idempotency-Key` on checkout.
- An order state machine in the domain model; invalid transitions return `409 Conflict`.
- Price snapshots on order lines: past orders keep the price they were bought at.
- A Redis cache for catalog reads, with version-based invalidation.
- A transactional outbox that sends events through RabbitMQ to a separate worker service.
- Raw SQL sales reports (`date_trunc`, `generate_series`, `GROUP BY`) backed by purpose-built indexes.
- Login rate limiting and account lockout.
- Refresh-token rotation with reuse detection.
- RFC 7807 `ProblemDetails` for every error, with field-level validation messages.
- Card numbers are validated with the Luhn algorithm; only the last 4 digits are kept.

## Tech Stack

| Area | Technology |
|---|---|
| Backend | .NET 10, ASP.NET Core Web API (controllers), Entity Framework Core 10 + Npgsql |
| Database | PostgreSQL 17 (snake_case schema, migrations, check constraints) |
| Cache | Redis 8 (StackExchange.Redis) |
| Messaging | RabbitMQ 4 (RabbitMQ.Client 7), transactional outbox, .NET Worker Service |
| Auth | ASP.NET Core Identity + JWT bearer (15-minute access tokens, 7-day rotated refresh tokens) |
| Validation, logging, docs | FluentValidation, Serilog, OpenAPI + Scalar |
| Frontend | React 19, TypeScript, Vite, React Router, TanStack Query, React Hook Form + Zod, Tailwind CSS 4, Recharts |
| Testing | xUnit v3, Shouldly, NSubstitute, WebApplicationFactory, Testcontainers, Vitest + React Testing Library |
| DevOps | Docker, Docker Compose, nginx, GitHub Actions |

## Architecture

ShopFlow follows **Clean Architecture**: dependencies point inwards, and the inner layers know nothing about the web, the database driver or Redis.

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

| Layer | Responsibility |
|---|---|
| **Domain** | Plain C# with no dependencies: `Product.DecreaseStock`, `Cart.AddItem`, `Order.Ship`... An invalid state cannot be created; rule violations throw `DomainException`. |
| **Application** | One service per use case (`OrderService`, `CartService`...). Declares what it needs from the outside world as interfaces: `IPaymentProvider`, `ICacheService`, `IOutbox`, `ICurrentUser`, `IReportQueries`. |
| **Infrastructure** | Implements those interfaces with EF Core, Redis, RabbitMQ and the payment provider. |
| **Api** | Thin: a controller calls one service method and returns the HTTP result. No `try/catch` in controllers; a global `IExceptionHandler` maps exceptions to status codes. |

Architecture tests fail the build if a layer references an outer one.

```
Browser ─► nginx (web) ─► /api ─► ShopFlow.Api ─► PostgreSQL
                                     │   └──────► Redis (catalog cache)
                                     └─ outbox ─► RabbitMQ ─► ShopFlow.Worker (e-mail)
```

See [docs/architecture.md](docs/architecture.md) for the request flow, the domain model (ER diagram) and the order state machine.

## Key Technical Decisions

### 1. Two customers, one item left: optimistic concurrency
`Product.Version` is mapped to PostgreSQL's `xmin` system column. EF Core adds `WHERE xmin = <value read>` to every `UPDATE products`. If another checkout changed the product after it was read, zero rows match and EF throws `DbUpdateConcurrencyException`.

`ConcurrencyRetry` then clears the change tracker, re-reads the current stock and tries again, up to 3 times. If every attempt conflicts, the API returns `409 Conflict`. A `CHECK (stock_quantity >= 0)` constraint is the last line of defense.

*Why not pessimistic locking (`SELECT ... FOR UPDATE`)?* Conflicts are rare: they only happen for the same product at the same moment. Not taking locks keeps the normal path fast.

**Proof:** `OrderConcurrencyTests` fires 10 parallel checkouts at a product with a stock of 1, against a real PostgreSQL database. Exactly one gets `201`, nine get `409`, and the stock ends at 0.

### 2. Idempotent checkout
`POST /api/orders` requires an `Idempotency-Key` header; without it the API returns `400`.
- The first request creates the order and returns `201`.
- A repeat with the same key returns the same order with `200` and `Idempotent-Replayed: true`.
- Two simultaneous requests with the same key are settled by a unique index on `(user_id, idempotency_key)`: the loser catches the violation and returns the winner's order.
- The key is unique **per user**, so guessing someone else's key reveals nothing.

The frontend creates the key when the checkout page opens, so a double click or a network retry is harmless.

### 3. One transaction for stock, payment outside it
Stock decrease, order creation (with price snapshots) and cart clearing commit together or not at all.

The card is charged **after** the commit, for two reasons: a remote call must not hold row locks, and a charge cannot be rolled back. If the payment fails, the order becomes `Cancelled` and the stock and cart are restored, so the customer can simply try again.

### 4. Order state machine in the domain
`Order` holds an explicit transition table:
- `Pending → Paid → Shipped → Delivered`
- `Pending → Cancelled`
- `Paid → Refunded`

The status has a private setter, so every transition goes through a method (`MarkAsPaid`, `Ship`...). An invalid transition throws `DomainException`, which the API returns as `409`.

### 5. Price snapshots
`OrderItem` copies `ProductName` and `UnitPrice` at checkout, and the shipping address is copied into the order as an owned type. Changing a price or an address later never rewrites history.

The cart, by contrast, stores no prices: it always shows the current price.

### 6. Transactional outbox instead of "save, then publish"
Publishing to RabbitMQ right after `SaveChanges` is a *dual write*: if the broker is down, or the process crashes in between, the event is lost. Instead:
1. The `OrderPlaced` event is inserted into `outbox_messages` **in the same transaction** that marks the order `Paid`.
2. A background publisher reads pending rows with `FOR UPDATE SKIP LOCKED`, which is safe with several API instances.
3. It publishes with publisher confirms and marks a row as processed only after the broker acknowledges it.

Delivery is at-least-once. This was verified by stopping RabbitMQ, placing an order, and watching the event arrive after the restart.

### 7. Cache invalidation by version, not by key
Cached catalog keys contain a version number: `catalog:s2:v42:product:clean-code`. Any product change (an admin edit, a checkout stock change, a cancellation) runs `INCR catalog:version`.

That single atomic, O(1) step invalidates every list page, filter combination and detail entry, without having to know which keys exist. Old entries expire by TTL.

The version is read before the database and bumped after the commit, so a concurrent reader cannot store stale data under the new version.

Redis is an accelerator, not a source of truth: a Redis failure is logged and treated as a cache miss, and `/health` reports `Degraded`.

### 8. Ratings are computed, not stored
A product's average rating and review count come from a correlated subquery in the same SQL statement as the product.

A denormalised `rating` column would have to be updated with every review. That update would also change the product's `xmin`, making concurrent checkouts of that product retry for no reason. The catalog cache keeps reads cheap, and a new review invalidates it.

Only buyers can review, checked against their paid, shipped or delivered orders. A unique `(product_id, user_id)` index stops a second review even when two requests race.

### 9. Indexes, and why each exists
| Index | Query it serves |
|---|---|
| `products (slug)` unique, `categories (slug)` unique | Product/category detail by slug; also enforces uniqueness |
| `products (category_id)` | Category filter (and the foreign key) |
| `products (is_active, created_at)` | Default "newest first" listing of active products |
| `orders (user_id, created_at)` | "My orders": read in index order, no sort step |
| `orders (status, created_at)` | Admin list with `?status=` filter and date ordering; the equality column comes first |
| `orders (paid_at) WHERE paid_at IS NOT NULL` | Sales report date range; the partial index skips unpaid orders and stays small |
| `orders (user_id, idempotency_key)` unique | Idempotency lookup and race protection |
| `reviews (product_id, user_id)` unique | One review per customer per product; rating subquery |
| `outbox_messages (occurred_at) WHERE processed_at IS NULL` | The publisher only scans pending events |

### 10. Why no MediatR, AutoMapper or FluentAssertions?
Their recent versions moved to commercial licenses. More importantly, the project does not need them:
- A use case is a plain service method that is easy to follow with *Go to Definition*.
- Mapping is a few explicit extension methods (`ProductMappings`, `OrderMappings`) that the compiler checks and a debugger can step through.
- Assertions use Shouldly.

### 11. Smaller decisions
- **Errors are exceptions plus one global handler**, not a `Result<T>` type. Controllers stay free of `try/catch`, and every error becomes a `ProblemDetails`.
- **Another user's order returns 404, not 403**, so the API does not reveal that the record exists.
- **Refresh tokens:**
  - Only a SHA-256 hash is stored, and tokens rotate on every use.
  - Presenting an already-rotated token revokes the user's whole token family, since that usually means the token was stolen.
- **Time:** `DateTime.Now` is never used. `TimeProvider` is injected, and every timestamp is UTC.
- **IDs** are UUID v7: time-ordered, so there is no index fragmentation, and generated in memory.
- **Money** is always `decimal`, stored as `numeric(18,2)`.
- **Discounts are a domain rule:** `ListPrice` must be higher than `Price` (or empty). This is enforced by the entity, the validator and a database check constraint.

## Getting Started

### Prerequisites
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (or Docker Engine with Compose v2)

### Run with Docker Compose

```bash
git clone https://github.com/KadirCakay/shopflow.git
cd shopflow
cp .env.example .env          # local-only settings: DB password, JWT key, demo passwords
docker compose up --build
```

On first start, the API applies the database migrations and seeds 14 categories, 40 products with photos, demo reviews and two user accounts.

| URL | Service |
|---|---|
| http://localhost:3000 | Web shop (nginx serves the React build and proxies `/api`) |
| http://localhost:8080/scalar | Interactive API reference (Scalar) |
| http://localhost:8080/health | Health check (PostgreSQL + Redis) |
| http://localhost:15672 | RabbitMQ management UI (credentials from `.env`) |

### Demo accounts

| Role | Email | Password |
|---|---|---|
| Customer | `customer@shopflow.local` | `Customer123!` |
| Admin | `admin@shopflow.local` | `Admin12345!` |

### Test cards
Use any future expiry date and any 3-digit CVV.

| Card number | Result |
|---|---|
| `4111 1111 1111 1111` | Payment succeeds |
| `4000 0000 0000 0002` | Declined, insufficient funds (the order is cancelled and the cart restored) |
| Any number that fails the Luhn check, e.g. `4111 1111 1111 1112` | `400 Bad Request` |

To watch the confirmation e-mail the worker "sends" after a successful order:

```bash
docker compose logs -f worker
```

### Local development (without containerising the apps)

```bash
docker compose up -d postgres redis rabbitmq

cd src/ShopFlow.Api
dotnet user-secrets set "Jwt:SigningKey" "a-local-signing-key-of-at-least-32-chars"
dotnet user-secrets set "ConnectionStrings:Default" "Host=localhost;Database=shopflow;Username=shopflow;Password=change-me-local-dev"
dotnet user-secrets set "RabbitMq:UserName" "shopflow"
dotnet user-secrets set "RabbitMq:Password" "change-me-local-dev"
dotnet user-secrets set "Seed:AdminPassword" "Admin12345!"
dotnet user-secrets set "Seed:CustomerPassword" "Customer123!"
dotnet run                                    # API on http://localhost:5080

cd ../../web
npm install
npm run dev                                   # web on http://localhost:5173 (proxies /api)
```

## Running Tests

```bash
dotnet test --solution ShopFlow.sln   # all backend tests (Docker must be running for Testcontainers)
cd web && npm test                    # frontend tests
```

| Project | What it covers | Tests |
|---|---|---|
| `ShopFlow.Domain.Tests` | Stock and price rules, cart merging, every valid and invalid order state transition, reviews, favorites, Luhn, architecture rules | 111 |
| `ShopFlow.Application.Tests` | Services with NSubstitute mocks: a failed payment restores stock, idempotent replays, cache invalidation, outbox, catalog filters and sorting, review eligibility, validators | 150 |
| `ShopFlow.Api.IntegrationTests` | Real HTTP against the API with **Testcontainers** (PostgreSQL, Redis, RabbitMQ): end-to-end checkout, the 10-way concurrency race, 401/403/404 rules, rate limiting, reports, outbox → RabbitMQ, card data never stored, buyers-only reviews | 73 |
| `ShopFlow.Worker.Tests` | Confirmation e-mail rendering | 2 |
| `web` (Vitest + React Testing Library) | API client token refresh (single-flight), URL ↔ filter parsing, product card, review form, Luhn, address form, order timeline, pagination | 48 |

Test names follow `Method_Condition_ExpectedResult`, for example `DecreaseStock_WhenQuantityExceedsStock_ThrowsDomainException`.

**Continuous integration:** GitHub Actions runs on every push and pull request. It builds the solution, runs every backend test (including Testcontainers), and runs the frontend lint, tests and production build. Compiler warnings are treated as errors.

## API Documentation

The OpenAPI document is served at `/openapi/v1.json`, and an interactive reference (Scalar) at **http://localhost:8080/scalar**. To call protected endpoints, paste the `accessToken` from `POST /api/auth/login` into Scalar's bearer authentication field.

| Area | Endpoints |
|---|---|
| Auth | `POST /api/auth/register`, `POST /api/auth/login` (rate limited), `POST /api/auth/refresh`, `GET /api/auth/me` |
| Catalog | `GET /api/categories`, `GET /api/products`, `GET /api/products/{slug}`, `GET /api/brands` |
| Reviews | `GET /api/products/{slug}/reviews`, `GET .../reviews/eligibility`, `POST .../reviews` (buyers only, once) |
| Favorites | `GET /api/favorites`, `GET /api/favorites/ids`, `PUT /api/favorites/{productId}`, `DELETE /api/favorites/{productId}` |
| Cart | `GET /api/cart`, `DELETE /api/cart`, `POST /api/cart/items`, `PUT /api/cart/items/{productId}`, `DELETE /api/cart/items/{productId}` |
| Addresses | `GET /api/addresses`, `POST /api/addresses`, `PUT /api/addresses/{id}`, `DELETE /api/addresses/{id}` |
| Orders | `POST /api/orders` (requires `Idempotency-Key`), `GET /api/orders`, `GET /api/orders/{id}`, `POST /api/orders/{id}/cancel` |
| Admin | `/api/admin/products` (CRUD, `PATCH .../stock`), `/api/admin/orders` (`?status=`, `/ship`, `/deliver`), `/api/admin/reports/{sales,top-products,low-stock}` |
| System | `GET /health` |

Product list query parameters: `search`, `categoryId`, `brand` (repeatable), `minPrice`, `maxPrice`, `minRating`, `inStock`, `onSale`, `sort`, `page`, `pageSize`.

**Status codes:**

| Code | Meaning |
|---|---|
| `200` | Read or update |
| `201` | Created, with a `Location` header |
| `204` | Deleted |
| `400` | Validation error (with field errors) |
| `401` | Not signed in |
| `403` | Wrong role |
| `404` | Missing, or belongs to another user |
| `409` | Business rule conflict (stock, invalid transition, concurrency) |
| `429` | Too many login attempts |
| `500` | Unexpected error (details only in the log) |

## Project Structure

```
shopflow/
├── src/
│   ├── ShopFlow.Domain/          # Entities, value objects, state machine, domain rules
│   ├── ShopFlow.Application/     # Use-case services, DTOs, validators, interfaces
│   ├── ShopFlow.Infrastructure/  # EF Core, migrations, seed data, Identity/JWT, Redis, RabbitMQ, payments
│   ├── ShopFlow.Api/             # Controllers, middleware, Program.cs
│   ├── ShopFlow.Contracts/       # Integration events shared with the worker
│   └── ShopFlow.Worker/          # Order confirmation consumer
├── tests/                        # Domain, Application, Api integration and Worker tests
├── web/                          # React + TypeScript + Vite frontend
│   └── src/
│       ├── api/                  # Fetch-based API client with token refresh
│       ├── components/           # Shared UI and layout (header, search, menus)
│       ├── features/             # catalog, cart, checkout, orders, reviews, favorites, account, auth, admin
│       ├── hooks/ lib/ routes/ types/
├── docs/                         # Architecture notes, screenshots, image credits
├── .github/workflows/ci.yml      # Build, test and lint on every push
└── docker-compose.yml            # api, worker, web, postgres, redis, rabbitmq
```

## AI-Assisted Development

This project was built with **Claude Code**, an AI coding agent, working from a detailed written specification. The architecture, business rules, HTTP contract and test strategy were defined up front, and the implementation proceeded phase by phase on feature branches. Each branch was merged into `main` only when everything was green.

### How the generated code was verified
- **Specification first.** Business rules (decimal money, price snapshots, 404 instead of 403, never storing card numbers) were fixed in writing before any code, so generated code could be checked against them.
- **Tests as the referee.** No phase was merged with a failing test. The riskiest claims are tested against real infrastructure, not mocks: the concurrency race, idempotency, the outbox and card-data storage run on real PostgreSQL, Redis and RabbitMQ via Testcontainers.
- **A strict compiler.** `TreatWarningsAsErrors`, nullable reference types and the recommended .NET analyzers are on in every project, so a whole class of plausible-looking mistakes does not compile.
- **Manual verification.** Each milestone was run end to end with `docker compose up --build`. This included failure drills: stopping RabbitMQ mid-order, recreating the API container, and hitting the login rate limit.
- **Screenshot review.** The UI was checked page by page on desktop and mobile from automated screenshots (`npm run screenshots`).

### Examples where the first generated version was wrong
1. **A new cart line was saved as an `UPDATE`.**
   - *What happened:* entities generate their own UUIDs in memory. EF Core assumes a key that already has a value belongs to an existing row, so adding an item to a cart produced `UPDATE cart_items ...` and failed.
   - *Caught by:* the cart tests.
   - *Fix:* `ValueGeneratedNever()` on every entity ID.
2. **A culture-dependent format that would have crashed in production.**
   - *What happened:* the confirmation e-mail formatted prices with the `tr-TR` culture. The container runs with `InvariantGlobalization`, which has no culture data, so this threw `CultureNotFoundException`.
   - *Caught by:* a unit test, before the code ever ran in Docker.
   - *Fix:* the e-mail now uses an invariant format.
3. **nginx kept sending traffic to a dead container.**
   - *What happened:* `proxy_pass http://api:8080` resolves the host name once, at startup. After the API container was recreated, the shop returned `502`.
   - *Caught by:* a Docker run.
   - *Fix:* Docker's DNS resolver with a variable upstream that is re-resolved every 10 seconds.
4. **The log contradicted the response.**
   - *What happened:* the request-logging middleware was registered inside the exception handler, so a `404` sent to the client was logged as `500`.
   - *Fix:* the middleware pipeline was reordered.
5. **A refactoring silently emptied a list.**
   - *What happened:* a search-and-replace rename turned `item.id !== product.id` into `item.id !== item.id`, which is always false. The "Similar products" row disappeared without any error.
   - *Caught by:* the screenshot review. Type-checking, lint and the unit tests had all passed.
   - *Related fix:* the same review found a missing product photo. An integration test now checks that every seeded image file exists.

## Roadmap

- [ ] iyzico sandbox payment provider (`IyzicoPaymentProvider`, behind the existing `IPaymentProvider` interface)
- [ ] Live demo deployment
- [ ] Refresh token in an `httpOnly` cookie (with CSRF protection) instead of `localStorage`
- [ ] Idempotent message consumer (store processed message IDs) so a redelivered event cannot send two e-mails
- [ ] Reject a different request body sent with an already-used idempotency key (`422`)
- [ ] Payment reconciliation job for orders left `Pending` if the process stops between commit and charge
- [ ] PostgreSQL full-text search or a `pg_trgm` index for product search (currently `ILIKE`)
- [ ] Migration bundle in the deployment pipeline instead of migrating on startup
- [ ] Time-zone-aware reports (days are UTC today)
- [ ] Product image upload and multiple images per product, coupons, review moderation and "was this helpful?" votes

## License

Released under the [MIT License](LICENSE).

Product photos are public domain (CC0 or Public Domain Mark); sources are listed in [docs/IMAGE_CREDITS.md](docs/IMAGE_CREDITS.md). All brand names in the demo catalog are fictional.
