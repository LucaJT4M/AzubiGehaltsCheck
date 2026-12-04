using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using AzubiGehaltsCheck.Api.Controllers;
using AzubiGehaltsCheck.Api.DTOs.Auth;
using AzubiGehaltsCheck.Domain.Entities;
using AzubiGehaltsCheck.Infrastructure.Identity;
using AzubiGehaltsCheck.Tests.Unit.Support;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Moq;
using SignInResult = Microsoft.AspNetCore.Identity.SignInResult;

namespace AzubiGehaltsCheck.Tests.Unit.Controllers;

public class AuthControllerTests : IDisposable
{
    private const string Provider = "AzubiGehaltsCheck";
    private const string HashName = "RefreshTokenHash";
    private const string ExpiryName = "RefreshTokenExpiryUtc";

    private readonly TestDatabase _db = new();

    public void Dispose() => _db.Dispose();

    private AuthController CreateController(
        Mock<UserManager<ApplicationUser>> userManager,
        string? cookies = null,
        ClaimsPrincipal? user = null)
    {
        var controller = new AuthController(
            userManager.Object,
            TestHelpers.SignInManager(userManager.Object).Object,
            new FakeJwtTokenService(),
            _db.Context,
            TestHelpers.AuditLogger(_db.Context));
        TestHelpers.Attach(controller, user, cookies);
        return controller;
    }

    private static string Hash(string value) =>
        Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

    private static object? Value(object target, string property) =>
        target.GetType().GetProperty(property)!.GetValue(target);

    private static void AllowIssuingTokens(Mock<UserManager<ApplicationUser>> userManager)
    {
        userManager
            .Setup(m => m.SetAuthenticationTokenAsync(
                It.IsAny<ApplicationUser>(), Provider, It.IsAny<string>(), It.IsAny<string>()))
            .ReturnsAsync(IdentityResult.Success);
        userManager
            .Setup(m => m.GetRolesAsync(It.IsAny<ApplicationUser>()))
            .ReturnsAsync(new List<string> { "User" });
    }

    private void StoreRefreshToken(ApplicationUser user, string plainToken, DateTimeOffset expiresAt)
    {
        _db.Context.UserTokens.Add(new IdentityUserToken<string>
        {
            UserId = user.Id,
            LoginProvider = Provider,
            Name = HashName,
            Value = Hash(plainToken)
        });
        _db.Context.UserTokens.Add(new IdentityUserToken<string>
        {
            UserId = user.Id,
            LoginProvider = Provider,
            Name = ExpiryName,
            Value = expiresAt.ToString("O")
        });
        _db.Context.SaveChanges();
    }

    // ---------- Register ----------

    [Fact]
    public async Task Register_Returns_Conflict_When_Email_Is_Already_Used()
    {
        var userManager = TestHelpers.UserManager(null);
        userManager.Setup(m => m.FindByEmailAsync("belegt@example.com"))
            .ReturnsAsync(new ApplicationUser { Email = "belegt@example.com" });

        var result = await CreateController(userManager)
            .Register(new RegisterRequest { Email = "belegt@example.com", Password = "Passwort123!" });

        result.Should().BeOfType<ConflictObjectResult>();
    }

    [Fact]
    public async Task Register_Returns_BadRequest_When_Identity_Rejects_The_User()
    {
        var userManager = TestHelpers.UserManager(null);
        userManager.Setup(m => m.FindByEmailAsync(It.IsAny<string>())).ReturnsAsync((ApplicationUser?)null);
        userManager.Setup(m => m.CreateAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>()))
            .ReturnsAsync(IdentityResult.Failed(new IdentityError { Description = "Passwort zu schwach" }));

        var result = await CreateController(userManager)
            .Register(new RegisterRequest { Email = "neu@example.com", Password = "Passwort123!" });

        result.Should().BeOfType<BadRequestObjectResult>()
            .Which.Value.Should().BeOfType<ProblemDetails>()
            .Which.Detail.Should().Contain("Passwort zu schwach");
    }

    [Fact]
    public async Task Register_Returns_500_When_The_Default_Role_Cannot_Be_Assigned()
    {
        var userManager = TestHelpers.UserManager(null);
        userManager.Setup(m => m.FindByEmailAsync(It.IsAny<string>())).ReturnsAsync((ApplicationUser?)null);
        userManager.Setup(m => m.CreateAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>()))
            .ReturnsAsync(IdentityResult.Success);
        userManager.Setup(m => m.AddToRoleAsync(It.IsAny<ApplicationUser>(), "User"))
            .ReturnsAsync(IdentityResult.Failed(new IdentityError { Description = "Rolle fehlt" }));

        var result = await CreateController(userManager)
            .Register(new RegisterRequest { Email = "neu@example.com", Password = "Passwort123!" });

        result.Should().BeOfType<ObjectResult>()
            .Which.StatusCode.Should().Be(500);
    }

    [Fact]
    public async Task Register_Issues_Tokens_And_Sets_The_Refresh_Cookie()
    {
        var userManager = TestHelpers.UserManager(null);
        userManager.Setup(m => m.FindByEmailAsync(It.IsAny<string>())).ReturnsAsync((ApplicationUser?)null);
        userManager.Setup(m => m.CreateAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>()))
            .ReturnsAsync(IdentityResult.Success);
        userManager.Setup(m => m.AddToRoleAsync(It.IsAny<ApplicationUser>(), "User"))
            .ReturnsAsync(IdentityResult.Success);
        AllowIssuingTokens(userManager);

        var controller = CreateController(userManager);
        var result = await controller.Register(new RegisterRequest { Email = "neu@example.com", Password = "Passwort123!" });

        var ok = result.Should().BeOfType<OkObjectResult>().Subject;
        Value(ok.Value!, "accessToken").Should().NotBeNull();
        Value(ok.Value!, "email").Should().Be("neu@example.com");
        Value(ok.Value!, "roles").Should().BeEquivalentTo(new[] { "User" });
        TestHelpers.SetCookieHeader(controller).Should().Contain("refreshToken=");
        userManager.Verify(m => m.SetAuthenticationTokenAsync(
            It.IsAny<ApplicationUser>(), Provider, HashName, It.IsAny<string>()), Times.Once);
        userManager.Verify(m => m.SetAuthenticationTokenAsync(
            It.IsAny<ApplicationUser>(), Provider, ExpiryName, It.IsAny<string>()), Times.Once);
    }

    // ---------- Login ----------

    [Fact]
    public async Task Login_Returns_Unauthorized_When_Email_Is_Unknown()
    {
        var userManager = TestHelpers.UserManager(null);
        userManager.Setup(m => m.FindByEmailAsync(It.IsAny<string>())).ReturnsAsync((ApplicationUser?)null);

        var result = await CreateController(userManager)
            .Login(new LoginRequest { Email = "unbekannt@example.com", Password = "Passwort123!" });

        result.Should().BeOfType<UnauthorizedObjectResult>();
    }

    [Fact]
    public async Task Login_Returns_Unauthorized_When_Password_Is_Wrong()
    {
        var userManager = TestHelpers.UserManager(null);
        userManager.Setup(m => m.FindByEmailAsync("user@example.com"))
            .ReturnsAsync(new ApplicationUser { Email = "user@example.com" });

        var signInManager = TestHelpers.SignInManager(userManager.Object);
        signInManager
            .Setup(m => m.CheckPasswordSignInAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>(), true))
            .ReturnsAsync(SignInResult.Failed);

        var controller = new AuthController(
            userManager.Object, signInManager.Object, new FakeJwtTokenService(), _db.Context, TestHelpers.AuditLogger(_db.Context));
        TestHelpers.Attach(controller);

        var result = await controller.Login(new LoginRequest { Email = "user@example.com", Password = "falsch" });

        result.Should().BeOfType<UnauthorizedObjectResult>();

        // Fehlversuch wird protokolliert, ohne Passwort oder Profildaten.
        _db.Context.AuditLogs.Should().ContainSingle(a =>
            a.Action == AuditAction.Login && !a.Successfull);
    }

    [Fact]
    public async Task Login_Returns_423_When_The_Account_Is_Locked_Out()
    {
        var userManager = TestHelpers.UserManager(null);
        userManager.Setup(m => m.FindByEmailAsync("user@example.com"))
            .ReturnsAsync(new ApplicationUser { Email = "user@example.com" });

        var signInManager = TestHelpers.SignInManager(userManager.Object);
        signInManager
            .Setup(m => m.CheckPasswordSignInAsync(It.IsAny<ApplicationUser>(), It.IsAny<string>(), true))
            .ReturnsAsync(SignInResult.LockedOut);

        var controller = new AuthController(
            userManager.Object, signInManager.Object, new FakeJwtTokenService(), _db.Context, TestHelpers.AuditLogger(_db.Context));
        TestHelpers.Attach(controller);

        var result = await controller.Login(new LoginRequest { Email = "user@example.com", Password = "falsch" });

        result.Should().BeOfType<ObjectResult>()
            .Which.StatusCode.Should().Be(423);
    }

    [Fact]
    public async Task Login_Issues_Tokens_For_Valid_Credentials()
    {
        var user = _db.SeedUser(email: "user@example.com");
        var userManager = TestHelpers.UserManager(null);
        userManager.Setup(m => m.FindByEmailAsync("user@example.com")).ReturnsAsync(user);

        var signInManager = TestHelpers.SignInManager(userManager.Object);
        signInManager
            .Setup(m => m.CheckPasswordSignInAsync(user, "richtig", true))
            .ReturnsAsync(SignInResult.Success);
        AllowIssuingTokens(userManager);

        var controller = new AuthController(
            userManager.Object, signInManager.Object, new FakeJwtTokenService(), _db.Context, TestHelpers.AuditLogger(_db.Context));
        TestHelpers.Attach(controller);

        var result = await controller.Login(new LoginRequest { Email = "user@example.com", Password = "richtig" });

        var ok = result.Should().BeOfType<OkObjectResult>().Subject;
        Value(ok.Value!, "accessToken").Should().Be($"access-token-for-{user.Id}");
        TestHelpers.SetCookieHeader(controller).Should().Contain("refreshToken=");

        // Erfolgreicher Login wird protokolliert.
        _db.Context.AuditLogs.Should().ContainSingle(a =>
            a.Action == AuditAction.Login && a.Successfull && a.UserId == user.Id);
    }

    // ---------- Me ----------

    [Fact]
    public void Me_Returns_The_Claims_Of_The_Current_User()
    {
        var userManager = TestHelpers.UserManager(TestDatabase.UserId);
        var controller = CreateController(
            userManager,
            user: TestHelpers.Principal(TestDatabase.UserId, "me@example.com", "User", "Admin"));

        var result = controller.Me();

        var value = result.Should().BeOfType<OkObjectResult>().Subject.Value!;
        Value(value, "userId").Should().Be(TestDatabase.UserId);
        Value(value, "email").Should().Be("me@example.com");
        Value(value, "roles").Should().BeEquivalentTo(new[] { "User", "Admin" });
    }

    // ---------- Refresh ----------

    [Fact]
    public async Task Refresh_Returns_Unauthorized_Without_Cookie()
    {
        var result = await CreateController(TestHelpers.UserManager(null)).Refresh();

        result.Should().BeOfType<UnauthorizedObjectResult>();
    }

    [Fact]
    public async Task Refresh_Returns_Unauthorized_For_An_Unknown_Token()
    {
        _db.SeedUser();

        var result = await CreateController(
            TestHelpers.UserManager(null),
            cookies: "refreshToken=unbekannt").Refresh();

        result.Should().BeOfType<UnauthorizedObjectResult>();
    }

    [Fact]
    public async Task Refresh_Returns_Unauthorized_When_The_Token_Expired_And_Clears_It()
    {
        var user = _db.SeedUser();
        const string plain = "abgelaufen";
        StoreRefreshToken(user, plain, DateTimeOffset.UtcNow.AddDays(-1));

        var userManager = TestHelpers.UserManager(null);
        userManager.Setup(m => m.FindByIdAsync(user.Id)).ReturnsAsync(user);
        userManager
            .Setup(m => m.RemoveAuthenticationTokenAsync(user, Provider, It.IsAny<string>()))
            .ReturnsAsync(IdentityResult.Success);

        var controller = CreateController(userManager, cookies: $"refreshToken={plain}");
        var result = await controller.Refresh();

        result.Should().BeOfType<UnauthorizedObjectResult>();
        userManager.Verify(m => m.RemoveAuthenticationTokenAsync(user, Provider, HashName), Times.Once);
        userManager.Verify(m => m.RemoveAuthenticationTokenAsync(user, Provider, ExpiryName), Times.Once);
    }

    [Fact]
    public async Task Refresh_Issues_New_Tokens_For_A_Valid_Token()
    {
        var user = _db.SeedUser();
        const string plain = "gueltig";
        StoreRefreshToken(user, plain, DateTimeOffset.UtcNow.AddDays(7));

        var userManager = TestHelpers.UserManager(null);
        userManager.Setup(m => m.FindByIdAsync(user.Id)).ReturnsAsync(user);
        userManager.Setup(m => m.GetAuthenticationTokenAsync(user, Provider, ExpiryName))
            .ReturnsAsync(DateTimeOffset.UtcNow.AddDays(7).ToString("O"));
        AllowIssuingTokens(userManager);

        var controller = CreateController(userManager, cookies: $"refreshToken={plain}");
        var result = await controller.Refresh();

        var ok = result.Should().BeOfType<OkObjectResult>().Subject;
        Value(ok.Value!, "accessToken").Should().Be($"access-token-for-{user.Id}");
        TestHelpers.SetCookieHeader(controller).Should().Contain("refreshToken=");
    }

    // ---------- Logout ----------

    [Fact]
    public async Task Logout_Returns_Unauthorized_When_No_User_Is_In_The_Token()
    {
        var result = await CreateController(TestHelpers.UserManager(null)).Logout();

        result.Should().BeOfType<UnauthorizedObjectResult>();
    }

    [Fact]
    public async Task Logout_Returns_Unauthorized_When_The_User_Does_Not_Exist()
    {
        var userManager = TestHelpers.UserManager(TestDatabase.UserId);
        userManager.Setup(m => m.FindByIdAsync(TestDatabase.UserId)).ReturnsAsync((ApplicationUser?)null);

        var result = await CreateController(userManager).Logout();

        result.Should().BeOfType<UnauthorizedObjectResult>();
    }

    [Fact]
    public async Task Logout_Clears_The_Refresh_Token()
    {
        var user = _db.SeedUser();
        var userManager = TestHelpers.UserManager(user.Id);
        userManager.Setup(m => m.FindByIdAsync(user.Id)).ReturnsAsync(user);
        userManager
            .Setup(m => m.RemoveAuthenticationTokenAsync(user, Provider, It.IsAny<string>()))
            .ReturnsAsync(IdentityResult.Success);

        var controller = CreateController(userManager);
        var result = await controller.Logout();

        result.Should().BeOfType<NoContentResult>();
        userManager.Verify(m => m.RemoveAuthenticationTokenAsync(user, Provider, HashName), Times.Once);
        userManager.Verify(m => m.RemoveAuthenticationTokenAsync(user, Provider, ExpiryName), Times.Once);
    }
}
