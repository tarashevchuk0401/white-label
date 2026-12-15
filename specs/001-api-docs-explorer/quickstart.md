# Quickstart: Interactive API Documentation Explorer

Validates the feature end-to-end once implemented. Assumes local dev setup per the repo's
`README.md` (`docker compose up -d`, backend running at `http://localhost:5080`).

## Prerequisites

- `docker compose up -d` is running (`api` + `postgres`), or `cd backend && dotnet run --project src/Host`
- A tenant seeded via `POST /api/dev/tenants` (see `README.md`) — needed for Scenario 3 below

## Scenario 1 — Every endpoint is listed (User Story 1, FR-001/FR-006)

1. Open `http://localhost:5080/swagger/index.html` in a browser.
2. Confirm all six current endpoints appear: `/api/auth/register`, `/login`, `/refresh`,
   `/logout`, `/api/tenant-config`, `/api/dev/tenants`.
3. Expected: every one is listed with a human-readable summary (not just a bare route), per
   `contracts/endpoint-annotations.md`.

## Scenario 2 — Try an unauthenticated endpoint (User Story 1, FR-002/FR-003)

1. On the documentation page, open `GET /api/tenant-config`.
2. Set the `X-Tenant-Id` header to a seeded tenant's slug (dev tenant resolution — see
   `CLAUDE.md`'s Tenant Resolution section) and execute it.
3. Expected: the page shows the real tenant-config response from the running instance.

## Scenario 3 — Try an authenticated endpoint (User Story 1, FR-004)

1. On the documentation page, execute `POST /api/auth/login` with a seeded user's credentials and
   copy the `accessToken` from the real response.
2. Use the page's "Authorize" affordance to paste that token as a bearer token.
3. Execute `POST /api/auth/logout`.
4. Expected: the request succeeds (200/204) using the token supplied through the page — no
   separate HTTP client needed.

## Scenario 4 — New endpoint shows up with no extra step (User Story 2, FR-006)

1. Add a trivial new `MapGet` endpoint to any module locally (temporary, for this check only).
2. Restart the backend and reload the documentation page.
3. Expected: the new endpoint appears automatically, even before any `.WithSummary()` is added to
   it — confirming FR-006 ("no silent omission").
4. Revert the temporary endpoint.

## Scenario 5 — Unreachable outside development (Edge case, FR-007)

1. Run the backend with `ASPNETCORE_ENVIRONMENT=Production` (or any non-Development value)
   locally.
2. Request `http://localhost:5080/swagger/index.html` and `http://localhost:5080/openapi/v1.json`.
3. Expected: both return 404 — neither is mapped outside `IsDevelopment()`.

## Scenario 6 — README points here (User Story 3, FR-008, SC-004)

1. Starting from `README.md`'s "Local development" section only, confirm it states the
   documentation page's URL (`http://localhost:5080/swagger/index.html`).
