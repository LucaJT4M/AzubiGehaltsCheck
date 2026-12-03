using AzubiGehaltsCheck.Api.Controllers;
using AzubiGehaltsCheck.Infrastructure.Identity;
using AzubiGehaltsCheck.Tests.Unit.Support;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace AzubiGehaltsCheck.Tests.Unit.Controllers;

public class AccountControllerTests : IDisposable
{
    private readonly TestDatabase _db = new();

    public void Dispose() => _db.Dispose();

    private AccountController CreateController(Mock<UserManager<ApplicationUser>> userManager)
    {
        var controller = new AccountController(_db.Context, userManager.Object);
        TestHelpers.Attach(controller, TestHelpers.Principal(TestDatabase.UserId));
        return controller;
    }

    [Fact]
    public async Task DeleteOwnAccount_Returns_Unauthorized_When_User_Is_Unknown()
    {
        var userManager = TestHelpers.UserManager(null);

        var result = await CreateController(userManager).DeleteOwnAccount(CancellationToken.None);

        result.Should().BeOfType<UnauthorizedResult>();
    }

    [Fact]
    public async Task DeleteOwnAccount_Returns_NotFound_When_No_Profile_Exists()
    {
        _db.SeedUser();
        var userManager = TestHelpers.UserManager(TestDatabase.UserId);

        var result = await CreateController(userManager).DeleteOwnAccount(CancellationToken.None);

        result.Should().BeOfType<NotFoundObjectResult>()
            .Which.Value.Should().Be("No profile Data found");
    }

    [Fact]
    public async Task DeleteOwnAccount_Returns_NotFound_When_Identity_User_Is_Missing()
    {
        _db.SeedUser();
        _db.SeedProfile();
        var userManager = TestHelpers.UserManager(TestDatabase.UserId);
        userManager.Setup(m => m.FindByIdAsync(TestDatabase.UserId)).ReturnsAsync((ApplicationUser?)null);

        var result = await CreateController(userManager).DeleteOwnAccount(CancellationToken.None);

        result.Should().BeOfType<NotFoundObjectResult>()
            .Which.Value.Should().Be("User not found");
    }

    [Fact]
    public async Task DeleteOwnAccount_Returns_BadRequest_When_Identity_Delete_Fails()
    {
        _db.SeedUser();
        _db.SeedProfile();
        var user = _db.Context.Users.Single();
        var userManager = TestHelpers.UserManager(TestDatabase.UserId);
        userManager.Setup(m => m.FindByIdAsync(TestDatabase.UserId)).ReturnsAsync(user);
        userManager.Setup(m => m.DeleteAsync(user)).ReturnsAsync(
            IdentityResult.Failed(new IdentityError { Code = "DeleteFailed", Description = "boom" }));

        var result = await CreateController(userManager).DeleteOwnAccount(CancellationToken.None);

        result.Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task DeleteOwnAccount_Deletes_The_User_And_Returns_Ok()
    {
        _db.SeedUser();
        _db.SeedProfile();
        var user = _db.Context.Users.Single();
        var userManager = TestHelpers.UserManager(TestDatabase.UserId);
        userManager.Setup(m => m.FindByIdAsync(TestDatabase.UserId)).ReturnsAsync(user);
        userManager.Setup(m => m.DeleteAsync(user)).ReturnsAsync(IdentityResult.Success);

        var result = await CreateController(userManager).DeleteOwnAccount(CancellationToken.None);

        result.Should().BeOfType<OkResult>();
        userManager.Verify(m => m.DeleteAsync(user), Times.Once);
    }
}
