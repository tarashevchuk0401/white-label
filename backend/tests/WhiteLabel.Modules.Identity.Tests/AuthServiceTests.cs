using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using Shouldly;
using WhiteLabel.SharedKernel.Entities;
using WhiteLabel.SharedKernel.Multitenancy;

namespace WhiteLabel.Modules.Identity.Tests;

/// <summary>
/// Exercises IAuthService directly — no HttpContext, no WebApplicationFactory, no HTTP pipeline
/// anywhere in this file (contracts/service-layer.md's verification rule for
/// 002-backend-layered-architecture).
/// </summary>
public class AuthServiceTests
{
    private static Mock<UserManager<ApplicationUser>> CreateUserManagerMock()
    {
        var store = new Mock<IUserStore<ApplicationUser>>();
        return new Mock<UserManager<ApplicationUser>>(store.Object, null!, null!, null!, null!, null!, null!, null!, null!);
    }

    private static Mock<SignInManager<ApplicationUser>> CreateSignInManagerMock(UserManager<ApplicationUser> userManager)
    {
        var contextAccessor = new Mock<IHttpContextAccessor>();
        var claimsFactory = new Mock<IUserClaimsPrincipalFactory<ApplicationUser>>();
        var schemes = new Mock<IAuthenticationSchemeProvider>();
        var confirmation = new Mock<IUserConfirmation<ApplicationUser>>();

        return new Mock<SignInManager<ApplicationUser>>(
            userManager,
            contextAccessor.Object,
            claimsFactory.Object,
            Options.Create(new IdentityOptions()),
            NullLogger<SignInManager<ApplicationUser>>.Instance,
            schemes.Object,
            confirmation.Object);
    }

    private static ApplicationUser CreateUser(Guid tenantId) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        Email = "user@example.com",
        UserName = "user@example.com",
    };

    private static RefreshToken CreateActiveRefreshToken(Guid userId, string hash) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = Guid.NewGuid(),
        UserId = userId,
        TokenHash = hash,
        ExpiresAt = DateTimeOffset.UtcNow.AddDays(1),
    };

    private sealed class Fixture
    {
        public Mock<UserManager<ApplicationUser>> UserManager { get; } = CreateUserManagerMock();
        public Mock<SignInManager<ApplicationUser>> SignInManager { get; }
        public Mock<ITenantContext> TenantContext { get; } = new();
        public Mock<ITokenService> TokenService { get; } = new();
        public Mock<IRefreshTokenStore> RefreshTokenStore { get; } = new();

        public Fixture()
        {
            SignInManager = CreateSignInManagerMock(UserManager.Object);
        }

        public AuthService CreateService() => new(
            UserManager.Object,
            SignInManager.Object,
            TenantContext.Object,
            TokenService.Object,
            RefreshTokenStore.Object);
    }

    [Fact]
    public async Task RegisterAsync_TenantUnresolved_ReturnsTenantUnresolved()
    {
        var fixture = new Fixture();
        fixture.TenantContext.SetupGet(t => t.TenantId).Returns((Guid?)null);

        var result = await fixture.CreateService().RegisterAsync("new@example.com", "Password123!");

        result.Outcome.ShouldBe(RegisterOutcome.TenantUnresolved);
    }

    [Fact]
    public async Task RegisterAsync_Success_AddsUserToMemberRole()
    {
        var fixture = new Fixture();
        var tenantId = Guid.NewGuid();
        fixture.TenantContext.SetupGet(t => t.TenantId).Returns(tenantId);
        fixture.UserManager
            .Setup(m => m.CreateAsync(It.IsAny<ApplicationUser>(), "Password123!"))
            .ReturnsAsync(IdentityResult.Success);

        var result = await fixture.CreateService().RegisterAsync("new@example.com", "Password123!");

        result.Outcome.ShouldBe(RegisterOutcome.Success);
        fixture.UserManager.Verify(
            m => m.AddToRoleAsync(It.Is<ApplicationUser>(u => u.TenantId == tenantId), AppRoles.Member),
            Times.Once);
    }

    [Fact]
    public async Task RegisterAsync_ValidationFailed_ReturnsErrors()
    {
        var fixture = new Fixture();
        fixture.TenantContext.SetupGet(t => t.TenantId).Returns(Guid.NewGuid());
        fixture.UserManager
            .Setup(m => m.CreateAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>()))
            .ReturnsAsync(IdentityResult.Failed(new IdentityError { Description = "Password too weak" }));

        var result = await fixture.CreateService().RegisterAsync("new@example.com", "weak");

        result.Outcome.ShouldBe(RegisterOutcome.ValidationFailed);
        result.Errors.ShouldNotBeNull();
        result.Errors.ShouldContain("Password too weak");
    }

    [Fact]
    public async Task LoginAsync_UnknownEmail_ReturnsInvalidCredentials()
    {
        var fixture = new Fixture();
        fixture.UserManager.Setup(m => m.FindByEmailAsync(It.IsAny<string>())).ReturnsAsync((ApplicationUser?)null);

        var result = await fixture.CreateService().LoginAsync("nobody@example.com", "Password123!");

        result.Outcome.ShouldBe(LoginOutcome.InvalidCredentials);
    }

    [Fact]
    public async Task LoginAsync_WrongPassword_ReturnsInvalidCredentials()
    {
        var fixture = new Fixture();
        var user = CreateUser(Guid.NewGuid());
        fixture.UserManager.Setup(m => m.FindByEmailAsync(user.Email!)).ReturnsAsync(user);
        fixture.SignInManager
            .Setup(s => s.CheckPasswordSignInAsync(user, "wrong", true))
            .ReturnsAsync(SignInResult.Failed);

        var result = await fixture.CreateService().LoginAsync(user.Email!, "wrong");

        result.Outcome.ShouldBe(LoginOutcome.InvalidCredentials);
    }

    [Fact]
    public async Task LoginAsync_Success_StoresNewRefreshTokenAndReturnsTokens()
    {
        var fixture = new Fixture();
        var user = CreateUser(Guid.NewGuid());
        fixture.UserManager.Setup(m => m.FindByEmailAsync(user.Email!)).ReturnsAsync(user);
        fixture.UserManager.Setup(m => m.GetRolesAsync(user)).ReturnsAsync(["Member"]);
        fixture.SignInManager
            .Setup(s => s.CheckPasswordSignInAsync(user, "Password123!", true))
            .ReturnsAsync(SignInResult.Success);
        fixture.TokenService
            .Setup(t => t.CreateAccessToken(user, It.IsAny<IEnumerable<string>>()))
            .Returns(("access-token", DateTimeOffset.UtcNow.AddMinutes(15)));
        fixture.TokenService
            .Setup(t => t.CreateRefreshToken())
            .Returns(("raw-refresh-token", "hashed", DateTimeOffset.UtcNow.AddDays(14)));

        var result = await fixture.CreateService().LoginAsync(user.Email!, "Password123!");

        result.Outcome.ShouldBe(LoginOutcome.Success);
        result.AccessToken.ShouldBe("access-token");
        result.RawRefreshToken.ShouldBe("raw-refresh-token");
        fixture.RefreshTokenStore.Verify(
            s => s.AddAsync(It.Is<RefreshToken>(t => t.UserId == user.Id && t.TokenHash == "hashed"), It.IsAny<CancellationToken>()),
            Times.Once);
        fixture.RefreshTokenStore.Verify(s => s.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RefreshAsync_UnknownHash_ReturnsInvalidOrExpiredToken()
    {
        var fixture = new Fixture();
        fixture.TokenService.Setup(t => t.Hash("raw")).Returns("hash");
        fixture.RefreshTokenStore.Setup(s => s.FindByHashAsync("hash", It.IsAny<CancellationToken>())).ReturnsAsync((RefreshToken?)null);

        var result = await fixture.CreateService().RefreshAsync("raw");

        result.Outcome.ShouldBe(RefreshOutcome.InvalidOrExpiredToken);
    }

    [Fact]
    public async Task RefreshAsync_AlreadyRotatedToken_RevokesChainAndReturnsReuseDetected()
    {
        var fixture = new Fixture();
        var token = CreateActiveRefreshToken(Guid.NewGuid(), "hash");
        token.RevokedAt = DateTimeOffset.UtcNow.AddMinutes(-1);
        fixture.TokenService.Setup(t => t.Hash("raw")).Returns("hash");
        fixture.RefreshTokenStore.Setup(s => s.FindByHashAsync("hash", It.IsAny<CancellationToken>())).ReturnsAsync(token);

        var result = await fixture.CreateService().RefreshAsync("raw");

        result.Outcome.ShouldBe(RefreshOutcome.ReuseDetected);
        fixture.RefreshTokenStore.Verify(s => s.RevokeChainAsync(token, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RefreshAsync_ExpiredToken_ReturnsInvalidOrExpiredToken()
    {
        var fixture = new Fixture();
        var token = CreateActiveRefreshToken(Guid.NewGuid(), "hash");
        token.ExpiresAt = DateTimeOffset.UtcNow.AddDays(-1);
        fixture.TokenService.Setup(t => t.Hash("raw")).Returns("hash");
        fixture.RefreshTokenStore.Setup(s => s.FindByHashAsync("hash", It.IsAny<CancellationToken>())).ReturnsAsync(token);

        var result = await fixture.CreateService().RefreshAsync("raw");

        result.Outcome.ShouldBe(RefreshOutcome.InvalidOrExpiredToken);
    }

    [Fact]
    public async Task RefreshAsync_ActiveToken_RotatesAndReturnsNewTokens()
    {
        var fixture = new Fixture();
        var user = CreateUser(Guid.NewGuid());
        var token = CreateActiveRefreshToken(user.Id, "old-hash");
        fixture.TokenService.Setup(t => t.Hash("raw")).Returns("old-hash");
        fixture.RefreshTokenStore.Setup(s => s.FindByHashAsync("old-hash", It.IsAny<CancellationToken>())).ReturnsAsync(token);
        fixture.UserManager.Setup(m => m.FindByIdAsync(user.Id.ToString())).ReturnsAsync(user);
        fixture.UserManager.Setup(m => m.GetRolesAsync(user)).ReturnsAsync([]);
        fixture.TokenService
            .Setup(t => t.CreateAccessToken(user, It.IsAny<IEnumerable<string>>()))
            .Returns(("new-access-token", DateTimeOffset.UtcNow.AddMinutes(15)));
        fixture.TokenService
            .Setup(t => t.CreateRefreshToken())
            .Returns(("new-raw-token", "new-hash", DateTimeOffset.UtcNow.AddDays(14)));

        var result = await fixture.CreateService().RefreshAsync("raw");

        result.Outcome.ShouldBe(RefreshOutcome.Success);
        result.AccessToken.ShouldBe("new-access-token");
        result.RawRefreshToken.ShouldBe("new-raw-token");
        token.RevokedAt.ShouldNotBeNull();
        token.ReplacedByTokenHash.ShouldBe("new-hash");
    }

    [Fact]
    public async Task LogoutAsync_ActiveToken_RevokesIt()
    {
        var fixture = new Fixture();
        var token = CreateActiveRefreshToken(Guid.NewGuid(), "hash");
        fixture.TokenService.Setup(t => t.Hash("raw")).Returns("hash");
        fixture.RefreshTokenStore.Setup(s => s.FindByHashAsync("hash", It.IsAny<CancellationToken>())).ReturnsAsync(token);

        await fixture.CreateService().LogoutAsync("raw");

        token.RevokedAt.ShouldNotBeNull();
        fixture.RefreshTokenStore.Verify(s => s.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task LogoutAsync_AlreadyRevokedToken_DoesNotSaveAgain()
    {
        var fixture = new Fixture();
        var token = CreateActiveRefreshToken(Guid.NewGuid(), "hash");
        token.RevokedAt = DateTimeOffset.UtcNow.AddMinutes(-5);
        fixture.TokenService.Setup(t => t.Hash("raw")).Returns("hash");
        fixture.RefreshTokenStore.Setup(s => s.FindByHashAsync("hash", It.IsAny<CancellationToken>())).ReturnsAsync(token);

        await fixture.CreateService().LogoutAsync("raw");

        fixture.RefreshTokenStore.Verify(s => s.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
