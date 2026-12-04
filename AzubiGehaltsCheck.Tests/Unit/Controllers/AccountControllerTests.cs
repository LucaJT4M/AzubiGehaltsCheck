using AzubiGehaltsCheck.Api.Controllers;
using AzubiGehaltsCheck.Domain.Entities;
using AzubiGehaltsCheck.Infrastructure.Identity;
using AzubiGehaltsCheck.Tests.Unit.Support;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace AzubiGehaltsCheck.Tests.Unit.Controllers;

public class AccountControllerTests : IDisposable
{
    private readonly TestDatabase _db = new();

    public void Dispose() => _db.Dispose();

    private AccountController CreateController(Mock<UserManager<ApplicationUser>> userManager)
    {
        var controller = new AccountController(
            _db.Context,
            userManager.Object,
            TestHelpers.AuditLogger(_db.Context));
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
        _db.Context.AuditLogs.Should().BeEmpty();
    }

    [Fact]
    public async Task DeleteOwnAccount_Deletes_The_User_Without_A_Profile()
    {
        _db.SeedUser();
        var user = _db.Context.Users.Single();
        var userManager = TestHelpers.UserManager(TestDatabase.UserId);
        userManager.Setup(m => m.FindByIdAsync(TestDatabase.UserId)).ReturnsAsync(user);
        userManager.Setup(m => m.DeleteAsync(user)).ReturnsAsync(IdentityResult.Success);

        var result = await CreateController(userManager).DeleteOwnAccount(CancellationToken.None);

        result.Should().BeOfType<OkResult>();
        userManager.Verify(m => m.DeleteAsync(user), Times.Once);
    }

    [Fact]
    public async Task DeleteOwnAccount_Deletes_The_User_And_Writes_An_Audit_Entry()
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

        await using var check = _db.CreateContext();
        (await check.Profiles.CountAsync()).Should().Be(0);

        var audit = await check.AuditLogs.SingleAsync();
        audit.UserId.Should().Be(TestDatabase.UserId);
        audit.Action.Should().Be(AuditAction.Delete);
        audit.Successfull.Should().BeTrue();
    }
}
