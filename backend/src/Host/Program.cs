using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using WhiteLabel.Host;
using WhiteLabel.Host.OpenApi;
using WhiteLabel.Host.Persistence;
using WhiteLabel.Modules.Identity;
using WhiteLabel.SharedKernel.Modules;
using WhiteLabel.SharedKernel.Multitenancy;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHttpContextAccessor();
builder.Services.AddMemoryCache();

builder.Services.AddScoped<TenantSaveChangesInterceptor>();
builder.Services.AddDbContext<AppDbContext>((sp, options) =>
{
    options.UseNpgsql(builder.Configuration.GetConnectionString("Default"));
    options.AddInterceptors(sp.GetRequiredService<TenantSaveChangesInterceptor>());
});

builder.Services.AddScoped<ITenantIdAccessor, TenantIdAccessor>();
builder.Services.AddScoped<ITenantContext, CurrentTenantService>();
builder.Services.AddScoped<ITenantRepository, EfTenantRepository>();
builder.Services.AddScoped<IRefreshTokenStore, EfRefreshTokenStore>();

// The one explicit exception to "modules self-register everything": AddEntityFrameworkStores
// needs AppDbContext, which Identity's own project can't see without creating a circular
// project reference (Host -> Identity -> Host). So this one line lives here instead.
builder.Services
    .AddIdentityCore<ApplicationUser>(options =>
    {
        options.Password.RequiredLength = 8;
        options.User.RequireUniqueEmail = false; // enforced per-tenant via a composite index instead
    })
    .AddRoles<ApplicationRole>()
    .AddSignInManager()
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders();

var corsAllowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options =>
{
    options.AddPolicy("Default", policy =>
        policy.WithOrigins(corsAllowedOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials()); // required so the httpOnly refresh-token cookie round-trips
});

// The single explicit list of modules — the only place in the app that enumerates them.
// Adding a future module = add it here + one ProjectReference on this project.
IWhiteLabelModule[] modules = [new IdentityModule()];

foreach (var module in modules)
{
    module.RegisterServices(builder.Services, builder.Configuration);
}

builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer<BearerSecuritySchemeTransformer>();
    options.AddOperationTransformer<TenantHeaderParameterTransformer>();
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
    app.MapOpenApi();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "WhiteLabel.Host v1"));

    // Dev convenience only: production applies migrations as an explicit deploy-pipeline step
    // (see deploy.yml) specifically to avoid multiple scaled-out instances racing to migrate.
    using var migrationScope = app.Services.CreateScope();
    await migrationScope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();

    app.MapDevEndpoints();
}

await SeedRolesAsync(app.Services);

app.UseHttpsRedirection();
app.UseCors("Default");

// Resolves the tenant for pre-auth requests (tenant-config, register, login, refresh) from the
// subdomain/dev header. Once authenticated, CurrentTenantService always prefers the JWT claim.
app.UseMiddleware<TenantResolutionMiddleware>();

app.UseAuthentication();
app.UseAuthorization();

foreach (var module in modules)
{
    module.MapEndpoints(app);
}

app.Run();

// Idempotent: safe to run on every boot, including across multiple scaled-out instances racing
// (RoleExistsAsync + CreateAsync is a check-then-act race, but the loser just gets a harmless
// duplicate-key error from the unique index on NormalizedName, not data corruption).
static async Task SeedRolesAsync(IServiceProvider services)
{
    using var scope = services.CreateScope();
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<ApplicationRole>>();

    foreach (var roleName in AppRoles.All)
    {
        if (!await roleManager.RoleExistsAsync(roleName))
        {
            await roleManager.CreateAsync(new ApplicationRole(roleName));
        }
    }
}

// Makes the top-level-statement Program class public so WebApplicationFactory<Program> can see
// it from the separate integration-tests assembly.
public partial class Program;
