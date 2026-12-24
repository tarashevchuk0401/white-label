using Microsoft.EntityFrameworkCore;
using WhiteLabel.Host;
using WhiteLabel.Host.Controllers;
using WhiteLabel.Host.Mvc;
using WhiteLabel.Host.OpenApi;
using WhiteLabel.Host.Persistence;
using WhiteLabel.Host.Services;
using WhiteLabel.Modules.Identity;
using WhiteLabel.Modules.Menu;
using WhiteLabel.Modules.Ordering;
using WhiteLabel.SharedKernel.Modules;
using WhiteLabel.SharedKernel.Multitenancy;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddHttpContextAccessor();
builder.Services.AddMemoryCache();

builder.Services.AddScoped<TenantSaveChangesInterceptor>();
builder.Services.AddDbContext<AppDbContext>((sp, options) =>
{
    // Role and OrderStatus are mapped to native Postgres enum types, so Npgsql needs to know
    // about them — must agree with modelBuilder.HasPostgresEnum<Role>()/HasPostgresEnum<OrderStatus>()
    // in AppDbContext.OnModelCreating.
    options.UseNpgsql(
        builder.Configuration.GetConnectionString("Default"),
        npgsqlOptions => npgsqlOptions.MapEnum<Role>().MapEnum<OrderStatus>());
    options.AddInterceptors(sp.GetRequiredService<TenantSaveChangesInterceptor>());
});

builder.Services.AddScoped<ITenantIdAccessor, TenantIdAccessor>();
builder.Services.AddScoped<ITenantContext, CurrentTenantService>();
builder.Services.AddScoped<ITenantRepository, EfTenantRepository>();
builder.Services.AddScoped<IRefreshTokenStore, EfRefreshTokenStore>();
builder.Services.AddScoped<IUserRepository, EfUserRepository>();
builder.Services.AddScoped<IMenuCategoryRepository, EfMenuCategoryRepository>();
builder.Services.AddScoped<IMenuDishRepository, EfMenuDishRepository>();
builder.Services.AddScoped<ICartRepository, EfCartRepository>();
builder.Services.AddScoped<IOrderRepository, EfOrderRepository>();
builder.Services.AddScoped<IDevTenantService, DevTenantService>();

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
IWhiteLabelModule[] modules = [new IdentityModule(), new MenuModule(), new OrderingModule()];

var mvcBuilder = builder.Services.AddControllers(options =>
{
    // DevTenantsController is dev/test-only tooling (seeds a tenant for manual testing and the
    // e2e suite) — removing it from the route table entirely outside IsDevelopment() keeps it
    // truly absent, the same class of mechanism as the retired
    // if (IsDevelopment()) { app.MapDevEndpoints(); } pattern, not a per-request runtime check.
    if (!builder.Environment.IsDevelopment())
    {
        options.Conventions.Add(new ExcludeOutsideDevelopmentConvention(typeof(DevTenantsController)));
    }
});
foreach (var module in modules)
{
    module.RegisterServices(builder.Services, builder.Configuration);
    mvcBuilder.AddApplicationPart(module.GetType().Assembly);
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
}

app.UseHttpsRedirection();
app.UseCors("Default");

// Resolves the tenant for pre-auth requests (tenant-config, register, login, refresh) from the
// subdomain/dev header. Once authenticated, CurrentTenantService always prefers the JWT claim.
app.UseMiddleware<TenantResolutionMiddleware>();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

// Makes the top-level-statement Program class public so WebApplicationFactory<Program> can see
// it from the separate integration-tests assembly.
public partial class Program;
