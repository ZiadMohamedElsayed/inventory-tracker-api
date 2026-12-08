# Inventory Tracker API

A RESTful inventory and order management API built with **ASP.NET Core 10**, **Entity Framework Core**, **PostgreSQL**, and **JWT authentication**.

This repository is the **final project (capstone) of the Microsoft Back-End Developer Professional Certificate**. It brings together the core skills from the program — C# and .NET, ASP.NET Core web APIs, EF Core data access, database migrations, authentication and authorization, validation, and performance-minded API design — in a single working application.

---

## About the project

The API models a small inventory system:

- **Inventory items** have a name, quantity, location, and an optional link to the order they belong to.
- **Orders** have a customer name, a placed date, and a collection of items.
- **Users** register and log in to receive a JWT. All inventory and order endpoints require authentication, and destructive operations require the **Admin** role.

The project intentionally follows production-style practices rather than the shortest possible implementation: DTOs instead of exposing entities, pagination, `AsNoTracking` reads, database-level referential actions, identity-backed authentication, and cache invalidation on writes.

---

## Features

- ✅ Create, read, and delete workflows for inventory items and orders
- ✅ JWT bearer authentication with ASP.NET Core Identity
- ✅ Role-based authorization (`Admin` / `User`)
- ✅ Account lockout after repeated failed logins
- ✅ EF Core migrations with a PostgreSQL database
- ✅ Request validation via data annotations
- ✅ Pagination with normalized page and page size
- ✅ DTO projections (no entity graphs leaked to clients, no N+1 queries)
- ✅ In-memory caching for read endpoints with version-based invalidation
- ✅ Response compression
- ✅ OpenAPI document in Development
- ✅ Automated integration tests (xUnit + `WebApplicationFactory`)
- ✅ GitHub Actions CI: tests (including a PostgreSQL migration check) plus a container build on every push and PR
- ✅ Ready-to-run HTTP request collection (`InventoryTrackerApi.http`)

---

## Tech stack

| Layer | Technology |
|---|---|
| Runtime | .NET 10 / ASP.NET Core 10 |
| API style | Controllers + `[ApiController]` |
| Data access | Entity Framework Core 10 |
| Database | PostgreSQL 17 |
| Identity | ASP.NET Core Identity (`IdentityCore`) |
| Auth | JWT bearer tokens (HS256) |
| Caching | `IMemoryCache` |
| Docs | Built-in OpenAPI |
| Testing | xUnit + `WebApplicationFactory` + SQLite in-memory |
| Containerization | Docker multi-stage build + Compose |
| CI | GitHub Actions |
| Tooling | `dotnet-ef`, user secrets |

---

## Project structure

```
InventoryTrackerApi/
├── src/
│   └── InventoryTrackerApi/
│       ├── Controllers/
│       │   ├── AuthController.cs          # Register and login endpoints
│       │   ├── InventoryController.cs     # Inventory CRUD endpoints
│       │   └── OrderController.cs         # Order endpoints
│       ├── Data/
│       │   └── InventoryTrackerContext.cs # EF Core context + relationship config
│       ├── Dtos/                          # Request/response contracts + pagination
│       ├── Migrations/                    # EF Core migration history
│       ├── Models/
│       │   ├── ApplicationUser.cs         # Identity user
│       │   ├── InventoryItem.cs           # Inventory entity
│       │   └── Order.cs                   # Order entity
│       ├── Services/
│       │   ├── CacheKeys.cs               # Cache keys + version helpers
│       │   └── TokenService.cs            # JWT creation
│       ├── Properties/launchSettings.json
│       ├── appsettings.json
│       ├── InventoryTrackerApi.http       # Example requests
│       ├── InventoryTrackerApi.csproj
│       └── Program.cs                     # Service wiring + startup seeding
├── tests/
│   └── InventoryTrackerApi.Tests/         # xUnit integration tests
├── .github/workflows/ci.yml               # CI: build, test, container image
├── .dockerignore
├── .env.example                           # Compose environment template
├── Dockerfile                             # Multi-stage build
├── docker-compose.yml
├── InventoryTrackerApi.slnx               # Solution (API + tests)
└── README.md
```

---

## Data model

```mermaid
erDiagram
    Order ||--o{ InventoryItem : contains
    Order {
        int OrderId PK
        string CustomerName
        datetime DatePlaced
    }
    InventoryItem {
        int ItemId PK
        string Name
        int Quantity
        string Location
        int OrderId FK
    }
```

`InventoryItem.OrderId` is nullable. Deleting an order does **not** delete its items; the foreign key is configured with `ON DELETE SET NULL`, so the items are released back into inventory.

Identity adds the standard `AspNetUsers`, `AspNetRoles`, and related tables. The EF Core model uses snake_case naming conventions, so the domain tables are `orders` and `inventory_items`; Identity's tables keep their conventional names.

---

## Getting started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- A PostgreSQL 17 server (or Docker)
- The EF Core CLI tool:

```bash
dotnet tool install --global dotnet-ef
```

### 1. Clone and restore

```bash
git clone <repository-url>
cd InventoryTrackerApi
dotnet restore
```

### 2. Configure the JWT signing key

The signing key is **not** stored in `appsettings.json`. It lives in user secrets:

```bash
dotnet user-secrets set "Jwt:Key" "$(openssl rand -base64 48)"
```

> The key must be at least 256 bits (32 bytes) because tokens are signed with HS256.

### 3. Start PostgreSQL and create the database

The default connection string in `appsettings.json` expects PostgreSQL on
`localhost:5432` with a database named `inventory`:

```text
Host=localhost;Port=5432;Database=inventory;Username=postgres;Password=
```

Start one with Docker, or point the connection string at your own server:

```bash
docker run --rm -d --name inventorytracker-db \
  -e POSTGRES_PASSWORD=postgres \
  -e POSTGRES_DB=inventory \
  -p 5432:5432 \
  postgres:17-alpine
```

Then apply the migrations:

```bash
dotnet ef database update --project src/InventoryTrackerApi
```

The schema lives in PostgreSQL; there is no local database file. If your server
requires a password, put it in user secrets instead of `appsettings.json`:

```bash
dotnet user-secrets set "ConnectionStrings:InventoryTrackerApi" \
  "Host=localhost;Port=5432;Database=inventory;Username=postgres;Password=<password>" \
  --project src/InventoryTrackerApi
```

### 4. Run the API

```bash
dotnet run --project src/InventoryTrackerApi
```

The default `http` profile listens on **http://localhost:5105**.

- OpenAPI document: `http://localhost:5105/openapi/v1.json`
- HTTPS profile: `dotnet run --project src/InventoryTrackerApi --launch-profile https` → `https://localhost:7116`

### 5. Try it out

Open [`src/InventoryTrackerApi/InventoryTrackerApi.http`](src/InventoryTrackerApi/InventoryTrackerApi.http) in Visual Studio, VS Code (REST Client), or Rider. It logs in first and reuses the returned token for the protected requests.

### 6. Run the tests

```bash
dotnet test
```

The test project boots the real API in memory with `WebApplicationFactory` and gives every test its own SQLite in-memory database. It does not need the dev database, your user secrets, or a running server. The suite covers authentication, role-based authorization, validation, pagination, and cache invalidation — including order deletion releasing its items.

One additional test is opt-in: set `TEST_POSTGRES_CONNECTION` to run the migrations against a real PostgreSQL database. CI sets it, so the provider path is verified on every push.

To run only the test project:

```bash
dotnet test tests/InventoryTrackerApi.Tests/InventoryTrackerApi.Tests.csproj
```

---

## Continuous integration

[`.github/workflows/ci.yml`](.github/workflows/ci.yml) runs on every push and pull request to `dev` and `main`. It has two jobs:

1. **Build and test** — checks out the repo, installs the .NET 10 SDK, restores, builds in `Release`, and runs the test suite. The job also starts a `postgres:17-alpine` service, and the migration test applies every migration to it. The TRX results are uploaded as a workflow artifact.
2. **Build container image** — after the tests pass, runs `docker build` to prove the `Dockerfile` still produces a working image from the `src/` layout.

The API tests use private SQLite in-memory databases; only the migration test talks to PostgreSQL.

Superseded runs on the same branch are cancelled automatically.

---

## Run with Docker

The `Dockerfile` is a multi-stage build: an SDK stage restores and publishes the app, and a smaller ASP.NET runtime image runs it. Compose starts two services: the API and a `postgres:17-alpine` database whose data lives in the `pgdata` named volume.

### With Compose

1. Create your environment file and fill in the values:

```bash
cp .env.example .env
# edit .env and set JWT_KEY and POSTGRES_PASSWORD
# (generate a key with: openssl rand -base64 48)
```

2. Build and start:

```bash
docker compose up --build
```

The API is available at **http://localhost:8080**.

The `db` service has a `pg_isready` healthcheck, and the API waits for it before starting. The container sets `Database__MigrateOnStartup=true`, so the first start applies all migrations to the fresh database. Data survives `docker compose down` / `up`; run `docker compose down -v` to delete the volume and start over.

To create an admin at startup instead of registering one, set `SEED_ADMIN_ENABLED=true` and fill in `SEED_ADMIN_USERNAME` / `SEED_ADMIN_PASSWORD` in `.env`.

### Without Compose

Compose is the supported path because it starts PostgreSQL for you. If you run the image directly, supply your own PostgreSQL connection string:

```bash
docker build -t inventorytracker-api .
docker run -d --name inventorytracker-api \
  -p 8080:8080 \
  -e Jwt__Key="<at-least-32-character-key>" \
  -e ConnectionStrings__InventoryTrackerApi="Host=<host>;Port=5432;Database=inventory;Username=<user>;Password=<password>" \
  inventorytracker-api
```

---

## Configuration

`appsettings.json` contains non-secret settings:

```json
{
  "ConnectionStrings": {
    "InventoryTrackerApi": "Host=localhost;Port=5432;Database=inventory;Username=postgres;Password="
  },
  "Database": {
    "MigrateOnStartup": false
  },
  "Jwt": {
    "Issuer": "InventoryTrackerApi",
    "Audience": "InventoryTrackerApi",
    "ExpiryMinutes": 60
  }
}
```

| Setting | Purpose |
|---|---|
| `ConnectionStrings:InventoryTrackerApi` | PostgreSQL connection string |
| `Database:MigrateOnStartup` | Apply migrations at startup (default `false`; enabled in Docker) |
| `Jwt:Issuer` / `Jwt:Audience` | Token validation values |
| `Jwt:ExpiryMinutes` | Token lifetime (default 60) |
| `Jwt:Key` | **User secret**, never committed |
| `Seed:Admin:Enabled` | Create/promote an admin at startup (default `false`) |
| `Seed:Admin:UserName` / `Seed:Admin:Password` / `Seed:Admin:Email` | Admin credentials for the seeder (`Password` required when enabled) |

Environment variables override JSON configuration: `Jwt__Key`, `ConnectionStrings__InventoryTrackerApi`, `Database__MigrateOnStartup`, `Seed__Admin__Enabled`, and so on.

---

## API reference

All routes are prefixed with `/api`. Send the token as:

```
Authorization: Bearer <token>
```

### Authentication

| Method | Route | Auth | Description |
|---|---|---|---|
| `POST` | `/api/auth/register` | Anonymous | Create a user and assign the `User` role |
| `POST` | `/api/auth/login` | Anonymous | Verify credentials and return a JWT |

Register request:

```json
{
  "username": "testuser",
  "email": "testuser@example.com",
  "password": "Test@1234"
}
```

Login request:

```json
{
  "username": "testuser",
  "password": "Test@1234"
}
```

Login response:

```json
{
  "token": "eyJhbGciOiJIUzI1NiIs..."
}
```

Possible login failures: `401` invalid credentials, `423` locked out, `403` account not confirmed.

### Inventory

| Method | Route | Auth | Description |
|---|---|---|---|
| `GET` | `/api/inventory?page=1&pageSize=20` | Bearer | Paginated inventory list |
| `GET` | `/api/inventory/{id}` | Bearer | Single inventory item |
| `POST` | `/api/inventory` | Bearer | Create an item |
| `DELETE` | `/api/inventory/{id}` | Bearer + **Admin** | Delete an item |

Create request:

```json
{
  "name": "Widget",
  "quantity": 10,
  "location": "Warehouse A"
}
```

Item response:

```json
{
  "itemId": 1,
  "name": "Widget",
  "quantity": 10,
  "location": "Warehouse A",
  "orderId": null
}
```

Paginated responses use a shared shape:

```json
{
  "items": [],
  "page": 1,
  "pageSize": 20,
  "totalCount": 0
}
```

### Orders

| Method | Route | Auth | Description |
|---|---|---|---|
| `GET` | `/api/orders?page=1&pageSize=20` | Bearer | Paginated order list with items |
| `GET` | `/api/orders/{id}` | Bearer | Single order with items |
| `POST` | `/api/orders` | Bearer | Create an order with new items |
| `DELETE` | `/api/orders/{id}` | Bearer + **Admin** | Delete an order and release its items |

Create request:

```json
{
  "customerName": "John Doe",
  "datePlaced": "2024-06-01T10:00:00Z",
  "items": [
    { "name": "Item 1", "quantity": 2, "location": "Warehouse A" },
    { "name": "Item 2", "quantity": 1, "location": "Warehouse B" }
  ]
}
```

`datePlaced` is optional and defaults to the current UTC time. When supplied, it must include a timezone offset (for example `2024-06-01T10:00:00Z`); an offset-less value returns `400 Bad Request`.

> **Important:** order creation only accepts **new** items. Supplying a non-zero `itemId` returns `400 Bad Request`, because orders must not silently attach existing inventory rows.

Order response:

```json
{
  "orderId": 1,
  "customerName": "John Doe",
  "datePlaced": "2024-06-01T10:00:00Z",
  "items": [
    { "itemId": 4, "name": "Item 1", "quantity": 2, "location": "Warehouse A" }
  ]
}
```

---

## Becoming an Admin

The API seeds the `Admin` and `User` roles at startup. To get an admin account
on a fresh database, enable the config-gated admin seed:

```bash
dotnet user-secrets set "Seed:Admin:Enabled" "true"  --project src/InventoryTrackerApi
dotnet user-secrets set "Seed:Admin:UserName" "testuser" --project src/InventoryTrackerApi
dotnet user-secrets set "Seed:Admin:Password" "Test@1234" --project src/InventoryTrackerApi
dotnet user-secrets set "Seed:Admin:Email" "testuser@example.com" --project src/InventoryTrackerApi
```

The seeder creates the user if it is missing and assigns the `Admin` role,
so it works before the first request and does not require a restart. It is
disabled by default and only runs when `Seed:Admin:Enabled` is `true`. In
Docker, set `SEED_ADMIN_ENABLED=true` and the matching `SEED_ADMIN_*` values.

Registration always assigns the `User` role; the seed is the intended way to
bootstrap an administrator.

Because roles are embedded in the JWT at login time, you must **log in again**
after a role change to receive a token with the updated claims.

```bash
TOKEN=$(curl -s -X POST http://localhost:5105/api/auth/login \
  -H 'Content-Type: application/json' \
  -d '{"username":"testuser","password":"Test@1234"}' \
  | grep -o '"token":"[^"]*"' | cut -d'"' -f4)

# Call a protected endpoint
curl http://localhost:5105/api/inventory \
  -H "Authorization: Bearer $TOKEN"
```

---

## Design notes

A few decisions are worth calling out:

- **`AddIdentityCore` instead of `AddIdentity`.** `AddIdentity` wires cookie authentication, which is unnecessary for a token-based API. `IdentityCore` + `SignInManager` + EF stores keeps Identity's user/role management while JWT bearer remains the default scheme.
- **PostgreSQL with snake_case naming.** The app uses `Npgsql` and `EFCore.NamingConventions`, so the domain tables are `orders` / `inventory_items` with snake_case columns. Migrations are generated for PostgreSQL and are provider-specific.
- **Config-gated admin seed.** The startup seeder only creates an admin when `Seed:Admin:Enabled` is true; there is no hardcoded username and no restart is needed.
- **UTC-normalised order dates.** `datePlaced` must include an offset; the API rejects `Kind=Unspecified` values because PostgreSQL's `timestamp with time zone` cannot store them unambiguously.
- **Roles travel in the token.** `TokenService` adds a `Role` claim per assigned role. Authorization never hits the database on each request.
- **Order creation accepts new items only.** This keeps the relationship unambiguous and prevents clients from repurposing inventory rows through the order endpoint.
- **Database-level `SET NULL`.** Deleting an order releases its items in the database, which also works with `ExecuteDeleteAsync` (a bulk delete that bypasses the change tracker).
- **DTO projections, not `Include`.** Read queries project directly into response DTOs, so each request is a single SQL query with no N+1 problem and no over-fetching.
- **Versioned cache keys.** Paginated list entries include a collection version. A write bumps the version, invalidating every cached page at once; single-item entries are evicted or refreshed individually. Entries use both sliding and absolute expiration.
- **Pagination is clamped.** `page` is at least 1 and `pageSize` is capped at 100 (default 20), protecting the API from oversized responses.
- **Bulk deletes.** Deletes use `ExecuteDeleteAsync` to issue a single `DELETE` statement.

---

## Known limitations / next steps

This is a learning project, so the scope is deliberately focused:

- No update (`PUT`/`PATCH`) endpoints yet.
- Tests are integration-level; there are no isolated unit tests for individual services.
- `IMemoryCache` is per-process; a distributed cache such as Redis would be needed to scale out.
- No refresh tokens or token revocation list.
- No rate limiting or request throttling.
- Migrations are generated for PostgreSQL only. SQLite is still used for the test suite via `EnsureCreated`, which bypasses migrations.
- CI runs tests and builds the image, but there is no automated deployment or registry push.

---

## License

No license has been specified for this project. It was built for educational purposes as part of the Microsoft Back-End Developer Professional Certificate.
