using System.Text.Json.Nodes;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace WhiteLabel.Host.OpenApi;

/// <summary>
/// Declares the dev-only "X-Tenant-Id" header (read directly off the request by
/// TenantResolutionMiddleware, never bound as a handler parameter) on the pre-auth endpoints that
/// actually need it, so Swagger UI — unlike Scalar, which allows arbitrary undeclared headers in
/// its try-it-out panel — renders an input field for it instead of silently dropping the header.
/// Also pre-fills known-working local dev-seeded values so "Try it out" doesn't start blank.
/// These are cosmetic Swagger defaults only, not an actual seed: if the referenced tenant/user
/// don't exist locally (e.g. after a fresh clone or `docker compose down -v`), seed them first —
/// see README.md's "Seed a tenant" step, then register a user under that tenant.
/// </summary>
internal sealed class TenantHeaderParameterTransformer : IOpenApiOperationTransformer
{
    private const string DevTenantSlug = "swagger-check";
    private const string DevEmail = "sw@example.com";
    private const string DevPassword = "Password123!";

    private static readonly HashSet<string> RelativePathsNeedingTenantHeader =
    [
        "api/auth/register",
        "api/auth/login",
        "api/tenant-config",
    ];

    public Task TransformAsync(OpenApiOperation operation, OpenApiOperationTransformerContext context, CancellationToken cancellationToken)
    {
        if (context.Description.RelativePath is not { } relativePath)
        {
            return Task.CompletedTask;
        }

        if (RelativePathsNeedingTenantHeader.Contains(relativePath))
        {
            operation.Parameters ??= [];
            operation.Parameters.Add(new OpenApiParameter
            {
                Name = "X-Tenant-Id",
                In = ParameterLocation.Header,
                Required = false,
                Description = "Dev-only tenant resolution: the tenant's slug or Guid id. Ignored once a request is authenticated — the JWT's tenant claim wins then.",
                Schema = new OpenApiSchema
                {
                    Type = JsonSchemaType.String,
                    Default = JsonValue.Create(DevTenantSlug),
                },
            });
        }

        if (relativePath == "api/auth/login" &&
            operation.RequestBody?.Content is { } content &&
            content.TryGetValue("application/json", out var mediaType) &&
            mediaType is not null)
        {
            mediaType.Example = new JsonObject { ["email"] = DevEmail, ["password"] = DevPassword };
        }

        return Task.CompletedTask;
    }
}
