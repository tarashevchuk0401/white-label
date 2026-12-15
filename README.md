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

## Local development

Prerequisites: .NET 10 SDK, Node 24 (see `frontend/.node-version`), Docker.

```bash
cp .env.example .env            # then edit POSTGRES_PASSWORD / JWT_SECRET if you want
docker compose up -d            # API + Postgres
cd frontend && npm install && npm start   # Angular dev server at http://localhost:4200
```

The Angular dev server proxies `/api` to the API container (`proxy.conf.json`), and the API's
`TenantResolutionMiddleware` resolves a tenant from the `X-Tenant-Id` header in development (real
subdomains don't exist against `localhost`) — see `frontend/src/environments/environment.development.ts`.

Seed a tenant through the dev-only endpoint (never shipped outside `IsDevelopment()`):

```bash
curl -X POST http://localhost:5080/api/dev/tenants \
  -H 'Content-Type: application/json' \
  -d '{"slug": "demo", "name": "Demo Co", "primaryColor": "#3f51b5"}'
```

This matches the default `devTenantHeader: 'demo'` in `environment.development.ts`.

Browse and try out the API from `http://localhost:5080/swagger` (dev-only, same gate as the
endpoint above) — lists every endpoint with its schema and lets you execute real requests,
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
