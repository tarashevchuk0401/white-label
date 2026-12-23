# white-label

A white-label application starter: an Angular frontend and a .NET backend set up to be re-themed
and re-extended per client, from one shared codebase and one multi-tenant deployment.

- **Theming** — each tenant's branding (colors, logo, name) is fetched at runtime and applied
  without a rebuild.
- **Pluggable modules** — features can be enabled per tenant. The backend enforces this per
  request; the frontend never even downloads a disabled feature's code.
- **Multi-tenant backend** — one deployment, one database, serving every tenant; tenant data is
  isolated via a `TenantId` column and an EF Core global query filter, not separate databases.

See [`CLAUDE.md`](./CLAUDE.md) for the full architecture writeup.

## Stack

| | |
|---|---|
| Frontend | Angular 22, standalone components, Signal Forms, `httpResource`/`rxResource`, Angular Material |
| Backend | .NET 10, ASP.NET Core MVC Controllers (layered per module: Controllers → Services → Repositories → Entities), EF Core + Npgsql |
| Database | PostgreSQL |
| Auth | Custom JWT on ASP.NET Core Identity (access token in memory, refresh token in an httpOnly cookie) |
| Unit tests | Vitest (frontend, CLI default), xUnit + Shouldly (backend) |
| E2E tests | Playwright |
| IaC | Bicep (Azure App Service, Static Web Apps, Postgres Flexible Server) |
| CI/CD | GitHub Actions → Azure via OIDC |

## Getting started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- Node 24 (see `frontend/.node-version` — `nvm use` picks it up automatically if you use nvm)
- Docker Desktop (or any Docker engine + Compose v2)

### Quickstart

```bash
cp .env.example .env                        # then edit POSTGRES_PASSWORD / JWT_SECRET if you want
docker compose up -d                        # API + Postgres + pgAdmin
cd frontend && npm install && npm start     # Angular dev server at http://localhost:4200
```

`docker compose up -d` builds and starts three containers:

| Service | URL | Notes |
|---|---|---|
| `api` | http://localhost:5080 | ASP.NET Core API; auto-applies EF Core migrations on startup in dev |
| `postgres` | `localhost:5433` | Mapped to a non-default host port so it won't clash with a local Postgres install |
| `pgadmin` | http://localhost:5050 | Log in with `PGADMIN_DEFAULT_EMAIL`/`PGADMIN_DEFAULT_PASSWORD` from `.env`, then register a server pointing at host `postgres`, port `5432`, using the `POSTGRES_*` credentials |

`docker-compose.override.yml` is picked up automatically (no flag needed) and gives the `api`
container hot reload: it runs `dotnet watch run` and bind-mounts `backend/`, so saving a backend
file takes effect without rebuilding the image. Delete that file, or pass
`-f docker-compose.yml` explicitly, to get the production-like built-once container instead.

The Angular dev server proxies `/api` to the API container (`proxy.conf.json`), and the API's
`TenantResolutionMiddleware` resolves a tenant from the `X-Tenant-Id` header in development (real
subdomains don't exist against `localhost`) — see `frontend/src/environments/environment.development.ts`.

### Seed a tenant and try it out end-to-end

The API has no sign-up flow for *tenants* (only for users within one), so create one through the
dev-only endpoint first — it's never reachable outside `IsDevelopment()`:

```bash
curl -X POST http://localhost:5080/api/dev/tenants \
  -H 'Content-Type: application/json' \
  -d '{
        "slug": "demo",
        "name": "Demo Co",
        "primaryColor": "#3f51b5",
        "enabledModules": ["Menu", "About us", "Contact", "Info"]
      }'
```

Then point the frontend at it: set `devTenantHeader` in
`frontend/src/environments/environment.development.ts` to the slug you just used (`'demo'` above)
— restart `npm start` if it was already running. Open http://localhost:4200 and you should land on
the tenant's Menu page, themed with the color you picked.

To see the **admin** side (`/configuration` — theme, menu, etc.), register an account through the
UI (top-right *Register*, or `/register` directly), then promote it to Admin — there's no
product-level way to do this yet, so it's a direct SQL update against the dev database:

```bash
docker exec white-label-postgres-1 psql -U whitelabel -d whitelabel \
  -c "UPDATE \"Users\" SET \"Role\" = 'admin' WHERE \"Email\" = 'you@example.com'"
```

Log out and back in (or just refresh — the role is re-read from the access token on next login) and
the *Configuration* link appears in the toolbar.

Browse and try out the API directly from `http://localhost:5080/swagger` (dev-only, same gate as
the endpoint above) — lists every endpoint with its schema and lets you execute real requests,
including authenticated ones via its "Authorize" field.

### Backend only

```bash
cd backend
dotnet build
dotnet test                      # unit tests; requires nothing extra
dotnet test tests/WhiteLabel.Host.IntegrationTests  # needs Docker (Testcontainers)
dotnet ef migrations add <Name> --project src/Host/WhiteLabel.Host.csproj --startup-project src/Host/WhiteLabel.Host.csproj
```

### Frontend only

```bash
cd frontend
npm start        # dev server
npm run build    # production build
npm test         # Vitest
npm run lint     # @angular-eslint
```

### End-to-end tests

```bash
cd e2e
npm install
npx playwright install --with-deps chromium
npm test          # boots the Angular dev server itself; API + Postgres must already be running
```

## Deploying

GitHub Actions (`.github/workflows/ci.yml`, `deploy.yml`) builds/tests on every PR and deploys to
Azure on push to `main` (targets the `dev` environment) or via manual dispatch (`staging`/`prod`).
See [`infra/README.md`](./infra/README.md) for the one-time Azure/OIDC setup this requires.

## Adding a new feature module

1. New class library under `backend/src/Modules/<Name>`, implementing `IWhiteLabelModule`
   (`WhiteLabel.SharedKernel.Modules`), with its own `Controllers/`, `Services/` (business logic
   behind an interface), and entities inheriting `TenantEntity` to get tenant isolation for free.
   Apply `[RequireModule("<Name>")]` to your controller.
2. Add it to the explicit module array in `backend/src/Host/Program.cs` and a `ProjectReference`
   on `WhiteLabel.Host.csproj`.
3. On the frontend, add a lazy route under `frontend/src/app/features/<name>/` with
   `canMatch: [featureEnabledGuard('<Name>')]`.
4. Toggle it per tenant via the `EnabledModules` column on the `Tenants` table (or the dev
   `/api/dev/tenants` endpoint's `enabledModules` field locally).
