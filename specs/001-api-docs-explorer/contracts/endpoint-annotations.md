# Contract: Endpoint documentation annotations

This is the per-endpoint checklist implementation must satisfy for FR-002/FR-006 (every endpoint
shows a method, path, parameters, response schema, and a human-readable summary — even endpoints
that had none before this feature). "Contract" here means the generated OpenAPI operation object
for each route, not a new wire format — the endpoints themselves are unchanged.

## `backend/src/Modules/Identity/IdentityModule.cs` (`MapEndpoints`)

| Route | Method | Annotations to add | Auth |
|---|---|---|---|
| `/api/auth/register` | POST | `.WithSummary("Register a new user for the current tenant")`, `.WithDescription(...)` | None (tenant resolved pre-auth) |
| `/api/auth/login` | POST | `.WithSummary("Authenticate and receive an access token")`, `.WithDescription(...)` | None |
| `/api/auth/refresh` | POST | `.WithSummary("Exchange a refresh-token cookie for a new access token")`, `.WithDescription(...)` | None (reads the `refresh_token` cookie itself) |
| `/api/auth/logout` | POST | `.WithSummary("Revoke the current refresh-token chain")`, `.WithDescription(...)` | Bearer (already `.RequireAuthorization()`) — must show the 🔒 lock / security requirement in the generated document |
| `/api/tenant-config` | GET | `.WithSummary("Fetch the current tenant's public branding/config")`, `.WithDescription(...)` | None (`.AllowAnonymous()`) |

## `backend/src/Host/DevEndpoints.cs` (`MapDevEndpoints`)

| Route | Method | Annotations to add | Auth |
|---|---|---|---|
| `/api/dev/tenants` | POST | `.WithSummary("Dev-only: seed a tenant")`, `.WithDescription("Only mapped when IsDevelopment(); used by local manual testing and the e2e suite.")` | None (`.AllowAnonymous()`) |

## Security scheme (document-level, not per-operation)

`BearerSecuritySchemeTransformer` (new, `backend/src/Host/OpenApi/BearerSecuritySchemeTransformer.cs`)
registers one `components.securitySchemes.bearerAuth` entry (`type: http`, `scheme: bearer`) and
one document-level `security` requirement referencing it — sufficient for today's single protected
endpoint (`/api/auth/logout`). See `research.md` §2 for why document-level rather than per-operation
is the right scope today.

## Verification

A passing implementation means: `GET /openapi/v1.json` (dev only) contains a non-empty `summary`
for all six operations above, and a `bearerAuth` entry under `components.securitySchemes`. The new
unit test (`OpenApiDocumentTests`, see `plan.md`) asserts exactly this.
