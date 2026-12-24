using Moq;
using Shouldly;

namespace WhiteLabel.Modules.Identity.Tests;

/// <summary>
/// Exercises IProfileService directly — no HttpContext, no WebApplicationFactory, no HTTP
/// pipeline anywhere in this file (contracts/service-layer.md's verification rule for
/// 002-backend-layered-architecture), matching AuthServiceTests.
/// </summary>
public class ProfileServiceTests
{
    private static ApplicationUser CreateUser(Guid tenantId) => new()
    {
        Id = Guid.NewGuid(),
        TenantId = tenantId,
        Email = "user@example.com",
        PasswordHash = "stored-hash",
    };

    private sealed class Fixture
    {
        public Mock<IUserRepository> UserRepository { get; } = new();

        public ProfileService CreateService() => new(UserRepository.Object);
    }

    [Fact]
    public async Task GetAsync_ExistingUser_ReturnsEmailRoleAndDetails()
    {
        var fixture = new Fixture();
        var user = CreateUser(Guid.NewGuid());
        user.Role = Role.Admin;
        user.FirstName = "Jane";
        user.LastName = "Doe";
        user.PhoneNumber = "555-1234";
        fixture.UserRepository.Setup(r => r.FindByIdAsync(user.Id, It.IsAny<CancellationToken>())).ReturnsAsync(user);

        var result = await fixture.CreateService().GetAsync(user.Id);

        result.ShouldNotBeNull();
        result.Id.ShouldBe(user.Id);
        result.Email.ShouldBe(user.Email);
        result.Role.ShouldBe("Admin");
        result.FirstName.ShouldBe("Jane");
        result.LastName.ShouldBe("Doe");
        result.PhoneNumber.ShouldBe("555-1234");
    }

    [Fact]
    public async Task GetAsync_UnknownUser_ReturnsNull()
    {
        var fixture = new Fixture();
        fixture.UserRepository
            .Setup(r => r.FindByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ApplicationUser?)null);

        var result = await fixture.CreateService().GetAsync(Guid.NewGuid());

        result.ShouldBeNull();
    }

    [Fact]
    public async Task UpdateAsync_ExistingUser_ReplacesAllThreeFieldsAndSaves()
    {
        var fixture = new Fixture();
        var user = CreateUser(Guid.NewGuid());
        fixture.UserRepository.Setup(r => r.FindByIdAsync(user.Id, It.IsAny<CancellationToken>())).ReturnsAsync(user);

        var result = await fixture.CreateService().UpdateAsync(
            user.Id,
            new UpdateProfileRequest("Jane", "Doe", "555-1234"));

        result.ShouldNotBeNull();
        result.FirstName.ShouldBe("Jane");
        result.LastName.ShouldBe("Doe");
        result.PhoneNumber.ShouldBe("555-1234");
        user.FirstName.ShouldBe("Jane");
        user.LastName.ShouldBe("Doe");
        user.PhoneNumber.ShouldBe("555-1234");
        fixture.UserRepository.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task UpdateAsync_EmptyOrWhitespaceValues_ClearsFieldsToNull(string blank)
    {
        var fixture = new Fixture();
        var user = CreateUser(Guid.NewGuid());
        user.FirstName = "Jane";
        user.LastName = "Doe";
        user.PhoneNumber = "555-1234";
        fixture.UserRepository.Setup(r => r.FindByIdAsync(user.Id, It.IsAny<CancellationToken>())).ReturnsAsync(user);

        var result = await fixture.CreateService().UpdateAsync(
            user.Id,
            new UpdateProfileRequest(blank, blank, blank));

        result.ShouldNotBeNull();
        result.FirstName.ShouldBeNull();
        result.LastName.ShouldBeNull();
        result.PhoneNumber.ShouldBeNull();
        user.FirstName.ShouldBeNull();
        user.LastName.ShouldBeNull();
        user.PhoneNumber.ShouldBeNull();
    }

    [Fact]
    public async Task UpdateAsync_ExistingUser_LeavesEmailRoleAndSecurityFieldsUntouched()
    {
        var fixture = new Fixture();
        var user = CreateUser(Guid.NewGuid());
        user.Role = Role.Admin;
        user.AccessFailedCount = 2;
        var lockoutEnd = DateTimeOffset.UtcNow.AddMinutes(5);
        user.LockoutEnd = lockoutEnd;
        fixture.UserRepository.Setup(r => r.FindByIdAsync(user.Id, It.IsAny<CancellationToken>())).ReturnsAsync(user);

        await fixture.CreateService().UpdateAsync(user.Id, new UpdateProfileRequest("Jane", null, null));

        user.Email.ShouldBe("user@example.com");
        user.Role.ShouldBe(Role.Admin);
        user.PasswordHash.ShouldBe("stored-hash");
        user.AccessFailedCount.ShouldBe(2);
        user.LockoutEnd.ShouldBe(lockoutEnd);
    }

    [Fact]
    public async Task UpdateAsync_UnknownUser_ReturnsNullAndDoesNotSave()
    {
        var fixture = new Fixture();
        fixture.UserRepository
            .Setup(r => r.FindByIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ApplicationUser?)null);

        var result = await fixture.CreateService().UpdateAsync(Guid.NewGuid(), new UpdateProfileRequest("Jane", "Doe", "555-1234"));

        result.ShouldBeNull();
        fixture.UserRepository.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
