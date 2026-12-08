using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using WhiteLabel.SharedKernel.Modules;

namespace WhiteLabel.Modules.Identity;

/// <summary>
/// Auth is the one module that's always enabled for every tenant (registration/login/tenant-config
/// have to work before any tenant-specific module gating can even apply), so its endpoints are
/// never wrapped in RequireModule — unlike every future feature module will be.
///
/// Note: unlike a typical module, this one does NOT call AddEntityFrameworkStores&lt;AppDbContext&gt;()
/// itself, because AppDbContext lives in Host and referencing it here would create a circular
/// project reference (Host -&gt; Identity -&gt; Host). That one line is wired directly in Host's
/// Program.cs instead — the single, deliberate exception to "modules self-register everything."
/// </summary>
public sealed class IdentityModule : IWhiteLabelModule
{
    public string Name => "Identity";

    public void RegisterServices(IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.AddScoped<ITokenService, TokenService>();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();

        // Deliberately NOT read eagerly here via configuration.Get<JwtOptions>(): this method runs
        // while the host is still being built, before every configuration source (including, in
        // tests, WebApplicationFactory's config overrides) is necessarily merged in yet. Binding
        // through IOptions<JwtOptions> instead defers the read to first actual use (the first
        // authenticated request), by which point configuration is fully assembled.
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtOptions>>((bearerOptions, jwtOptionsAccessor) =>
            {
                var jwtOptions = jwtOptionsAccessor.Value;
                bearerOptions.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = jwtOptions.Issuer,
                    ValidateAudience = true,
                    ValidAudience = jwtOptions.Audience,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.Secret)),
                    ClockSkew = TimeSpan.FromSeconds(30),
                };
            });

        services.AddAuthorization();
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        var auth = endpoints.MapGroup("/api/auth");
        auth.MapPost("/register", AuthEndpoints.RegisterAsync);
        auth.MapPost("/login", AuthEndpoints.LoginAsync);
        auth.MapPost("/refresh", AuthEndpoints.RefreshAsync);
        auth.MapPost("/logout", AuthEndpoints.LogoutAsync).RequireAuthorization();

        endpoints.MapGet("/api/tenant-config", AuthEndpoints.GetTenantConfigAsync).AllowAnonymous();
    }
}
