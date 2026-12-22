using System.IdentityModel.Tokens.Jwt;
using Microsoft.Extensions.Options;
using Shouldly;
using WhiteLabel.Modules.Identity;
using WhiteLabel.SharedKernel.Multitenancy;

namespace WhiteLabel.Modules.Identity.Tests;

public class TokenServiceTests
{
    private static TokenService CreateService(JwtOptions? options = null) =>
        new(Options.Create(options ?? new JwtOptions { Secret = new string('s', 32) }));

    private static ApplicationUser CreateUser() => new()
    {
        Id = Guid.NewGuid(),
        TenantId = Guid.NewGuid(),
        Email = "user@example.com",
        UserName = "user@example.com",
    };

    [Fact]
    public void CreateAccessToken_IncludesTenantIdClaim()
    {
        var user = CreateUser();
        var (accessToken, _) = CreateService().CreateAccessToken(user, roles: []);

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(accessToken);

        jwt.Claims.First(c => c.Type == TenantClaimTypes.TenantId).Value.ShouldBe(user.TenantId.ToString());
    }

    [Fact]
    public void CreateAccessToken_IncludesRoleClaims()
    {
        var user = CreateUser();
        var (accessToken, _) = CreateService().CreateAccessToken(user, roles: ["Admin", "Member"]);

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(accessToken);
        var roleValues = jwt.Claims.Where(c => c.Type == TenantClaimTypes.Role).Select(c => c.Value);

        roleValues.ShouldBe(["Admin", "Member"], ignoreOrder: true);
    }

    [Fact]
    public void CreateAccessToken_UsesShortRoleClaimType_NotDefaultClaimTypesRole()
    {
        var user = CreateUser();
        var (accessToken, _) = CreateService().CreateAccessToken(user, roles: ["Admin"]);

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(accessToken);

        jwt.Claims.ShouldContain(c => c.Type == "role" && c.Value == "Admin");
        jwt.Claims.ShouldNotContain(c => c.Type == System.Security.Claims.ClaimTypes.Role);
    }

    [Fact]
    public void CreateRefreshToken_HashMatchesHashOfRawToken()
    {
        var service = CreateService();
        var (rawToken, tokenHash, _) = service.CreateRefreshToken();

        service.Hash(rawToken).ShouldBe(tokenHash);
    }

    [Fact]
    public void CreateRefreshToken_ProducesDifferentTokensEachTime()
    {
        var service = CreateService();

        var first = service.CreateRefreshToken();
        var second = service.CreateRefreshToken();

        first.RawToken.ShouldNotBe(second.RawToken);
    }
}
