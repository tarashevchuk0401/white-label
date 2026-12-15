using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Shouldly;

namespace WhiteLabel.Host.IntegrationTests;

public class OpenApiDocumentTests(WhiteLabelApiFactory factory) : IClassFixture<WhiteLabelApiFactory>
{
    [Fact]
    public async Task OpenApiDocument_IsReachableInDevelopment_AndAdvertisesBearerAuth()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync("/openapi/v1.json");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        document.RootElement
            .GetProperty("components")
            .GetProperty("securitySchemes")
            .TryGetProperty("Bearer", out _)
            .ShouldBeTrue();
    }

    [Theory]
    [InlineData("/api/auth/register", "post")]
    [InlineData("/api/auth/login", "post")]
    [InlineData("/api/auth/refresh", "post")]
    [InlineData("/api/auth/logout", "post")]
    [InlineData("/api/tenant-config", "get")]
    [InlineData("/api/dev/tenants", "post")]
    public async Task OpenApiDocument_HasNonEmptySummary_ForEveryEndpoint(string path, string method)
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync("/openapi/v1.json");
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        var summary = document.RootElement
            .GetProperty("paths")
            .GetProperty(path)
            .GetProperty(method)
            .GetProperty("summary")
            .GetString();

        summary.ShouldNotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task DocumentationPage_IsReachableInDevelopment()
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync("/swagger/index.html");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task OpenApiDocumentAndDocumentationPage_AreUnreachable_OutsideDevelopment()
    {
        await using var productionFactory = factory.WithWebHostBuilder(builder => builder.UseEnvironment("Production"));
        var client = productionFactory.CreateClient();

        (await client.GetAsync("/openapi/v1.json")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await client.GetAsync("/swagger/index.html")).StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }
}
