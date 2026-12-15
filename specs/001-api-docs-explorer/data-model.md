# Data Model: Interactive API Documentation Explorer

This feature introduces no persisted domain entities and touches no database schema — the spec's
"Key Entities" section was intentionally omitted for this reason. The only structured "data" it
produces is the generated OpenAPI document itself, extended with one new component.

## OpenAPI document (generated, not persisted)

Already produced today by `Microsoft.AspNetCore.OpenApi` at `/openapi/v1.json`. This feature adds
to its shape, it does not replace it:

| Element | Before this feature | After this feature |
|---|---|---|
| `paths.*.summary` / `description` | Absent for all 6 endpoints | Present, human-readable, set via `.WithSummary()`/`.WithDescription()` at each endpoint's call site |
| `paths.*.requestBody` / `responses` schemas | Already inferred from C# handler signatures | Unchanged, except where `.Produces<T>()` is added to make an otherwise-ambiguous response type explicit |
| `components.securitySchemes` | Absent | New `bearerAuth` scheme (`type: http`, `scheme: bearer`), added by `BearerSecuritySchemeTransformer` |
| `security` (document-level requirement) | Absent | References `bearerAuth`, so Swagger UI offers an "Authorize" button |

## BearerSecuritySchemeTransformer (new type, not a domain entity)

A stateless `IOpenApiDocumentTransformer` implementation. Its only responsibility is mutating the
in-memory `OpenApiDocument` during generation to add the `bearerAuth` scheme and security
requirement described above. It holds no state and persists nothing.
