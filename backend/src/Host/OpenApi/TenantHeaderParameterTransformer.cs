using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace WhiteLabel.Host.OpenApi;

/// <summary>
/// Declares the dev-only "X-Tenant-Id" header (read directly off the request by
/// TenantResolutionMiddleware, never bound as a handler parameter) on the pre-auth endpoints that
/// actually need it, so Swagger UI — unlike Scalar, which allows arbitrary undeclared headers in
/// its try-it-out panel — renders an input field for it instead of silently dropping the header.
/// </summary>
internal sealed class TenantHeaderParameterTransformer : IOpenApiOperationTransformer
{
    private static readonly HashSet<string> RelativePathsNeedingTenantHeader =
    [
        "api/auth/register",
        "api/auth/login",
        "api/tenant-config",
    ];

    public Task TransformAsync(OpenApiOperation operation, OpenApiOperationTransformerContext context, CancellationToken cancellationToken)
    {
        if (context.Description.RelativePath is not { } relativePath || !RelativePathsNeedingTenantHeader.Contains(relativePath))
        {
            return Task.CompletedTask;
        }

        operation.Parameters ??= [];
        operation.Parameters.Add(new OpenApiParameter
        {
            Name = "X-Tenant-Id",
            In = ParameterLocation.Header,
            Required = false,
            Description = "Dev-only tenant resolution: the tenant's slug or Guid id. Ignored once a request is authenticated — the JWT's tenant claim wins then.",
            Schema = new OpenApiSchema { Type = JsonSchemaType.String },
        });

        return Task.CompletedTask;
    }
}
