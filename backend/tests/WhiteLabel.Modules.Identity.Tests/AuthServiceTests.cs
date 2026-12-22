using Microsoft.AspNetCore.Identity;
using Moq;
using Shouldly;
using WhiteLabel.SharedKernel.Multitenancy;

namespace WhiteLabel.Modules.Identity.Tests;

/// <summary>
/// Exercises IAuthService directly — no HttpContext, no WebApplicationFactory, no HTTP pipeline
/// anywhere in this file (contracts/service-layer.md's verification rule for
/// 002-backend-layered-architecture).
/// </summary>
public class AuthServiceTests
{
    private static ApplicationUser CreateUser(Guid tenantId) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        Email = "user@example.com",
        PasswordHash = "stored-hash",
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
        public Mock<IUserRepository> UserRepository { get; } = new();
        public Mock<IPasswordHasher<ApplicationUser>> PasswordHasher { get; } = new();
        public Mock<ITenantContext> TenantContext { get; } = new();
        public Mock<ITokenService> TokenService { get; } = new();
        public Mock<IRefreshTokenStore> RefreshTokenStore { get; } = new();

        public AuthService CreateService() => new(
            UserRepository.Object,
            PasswordHasher.Object,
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
    public async Task RegisterAsync_Success_CreatesUserWithMemberRole()
    {
        var fixture = new Fixture();
        var tenantId = Guid.NewGuid();
        fixture.TenantContext.SetupGet(t => t.TenantId).Returns(tenantId);
        fixture.UserRepository
            .Setup(r => r.FindByEmailAsync("new@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync((ApplicationUser?)null);
        fixture.PasswordHasher
            .Setup(h => h.HashPassword(It.IsAny<ApplicationUser>(), "Password123!"))
            .Returns("hashed-password");

        var result = await fixture.CreateService().RegisterAsync("new@example.com", "Password123!");

        result.Outcome.ShouldBe(RegisterOutcome.Success);
        fixture.UserRepository.Verify(
            r => r.AddAsync(
                It.Is<ApplicationUser>(u => u.TenantId == tenantId && u.Role == Role.Member && u.PasswordHash == "hashed-password"),
                It.IsAny<CancellationToken>()),
            Times.Once);
        fixture.UserRepository.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RegisterAsync_DuplicateEmail_ReturnsValidationFailed()
    {
        var fixture = new Fixture();
        fixture.TenantContext.SetupGet(t => t.TenantId).Returns(Guid.NewGuid());
        fixture.UserRepository
            .Setup(r => r.FindByEmailAsync("new@example.com", It.IsAny<CancellationToken>()))
            .ReturnsAsync(CreateUser(Guid.NewGuid()));

        var result = await fixture.CreateService().RegisterAsync("new@example.com", "Password123!");

        result.Outcome.ShouldBe(RegisterOutcome.ValidationFailed);
        fixture.UserRepository.Verify(r => r.AddAsync(It.IsAny<ApplicationUser>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task LoginAsync_UnknownEmail_ReturnsInvalidCredentials()
    {
        var fixture = new Fixture();
        fixture.UserRepository
            .Setup(r => r.FindByEmailAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ApplicationUser?)null);

        var result = await fixture.CreateService().LoginAsync("nobody@example.com", "Password123!");

        result.Outcome.ShouldBe(LoginOutcome.InvalidCredentials);
    }

    [Fact]
    public async Task LoginAsync_WrongPassword_ReturnsInvalidCredentialsAndIncrementsFailedCount()
    {
        var fixture = new Fixture();
        var user = CreateUser(Guid.NewGuid());
        fixture.UserRepository.Setup(r => r.FindByEmailAsync(user.Email, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        fixture.PasswordHasher
            .Setup(h => h.VerifyHashedPassword(user, user.PasswordHash, "wrong"))
            .Returns(PasswordVerificationResult.Failed);

        var result = await fixture.CreateService().LoginAsync(user.Email, "wrong");

        result.Outcome.ShouldBe(LoginOutcome.InvalidCredentials);
        user.AccessFailedCount.ShouldBe(1);
        fixture.UserRepository.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task LoginAsync_FifthFailedAttempt_LocksAccountAndResetsCounter()
    {
        var fixture = new Fixture();
        var user = CreateUser(Guid.NewGuid());
        user.AccessFailedCount = 4;
        fixture.UserRepository.Setup(r => r.FindByEmailAsync(user.Email, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        fixture.PasswordHasher
            .Setup(h => h.VerifyHashedPassword(user, user.PasswordHash, "wrong"))
            .Returns(PasswordVerificationResult.Failed);

        await fixture.CreateService().LoginAsync(user.Email, "wrong");

        user.AccessFailedCount.ShouldBe(0);
        user.LockoutEnd.ShouldNotBeNull();
        user.LockoutEnd!.Value.ShouldBeGreaterThan(DateTimeOffset.UtcNow);
    }

    [Fact]
    public async Task LoginAsync_LockedOutAccount_ReturnsInvalidCredentials_WithoutCheckingPassword()
    {
        var fixture = new Fixture();
        var user = CreateUser(Guid.NewGuid());
        user.LockoutEnd = DateTimeOffset.UtcNow.AddMinutes(5);
        fixture.UserRepository.Setup(r => r.FindByEmailAsync(user.Email, It.IsAny<CancellationToken>())).ReturnsAsync(user);

        var result = await fixture.CreateService().LoginAsync(user.Email, "Password123!");

        result.Outcome.ShouldBe(LoginOutcome.InvalidCredentials);
        fixture.PasswordHasher.Verify(
            h => h.VerifyHashedPassword(It.IsAny<ApplicationUser>(), It.IsAny<string>(), It.IsAny<string>()),
            Times.Never);
    }

    [Fact]
    public async Task LoginAsync_Success_StoresNewRefreshTokenAndReturnsTokens()
    {
        var fixture = new Fixture();
        var user = CreateUser(Guid.NewGuid());
        fixture.UserRepository.Setup(r => r.FindByEmailAsync(user.Email, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        fixture.PasswordHasher
            .Setup(h => h.VerifyHashedPassword(user, user.PasswordHash, "Password123!"))
            .Returns(PasswordVerificationResult.Success);
        fixture.TokenService
            .Setup(t => t.CreateAccessToken(user, Role.Member))
            .Returns(("access-token", DateTimeOffset.UtcNow.AddMinutes(15)));
        fixture.TokenService
            .Setup(t => t.CreateRefreshToken())
            .Returns(("raw-refresh-token", "hashed", DateTimeOffset.UtcNow.AddDays(14)));

        var result = await fixture.CreateService().LoginAsync(user.Email, "Password123!");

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
        fixture.UserRepository.Setup(r => r.FindByIdAsync(user.Id, It.IsAny<CancellationToken>())).ReturnsAsync(user);
        fixture.TokenService
            .Setup(t => t.CreateAccessToken(user, Role.Member))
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
