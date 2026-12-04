using System.Security.Claims;
using AutoMapper;
using AzubiGehaltsCheck.Api.Mapping;
using AzubiGehaltsCheck.Infrastructure.Audit;
using AzubiGehaltsCheck.Infrastructure.Data;
using AzubiGehaltsCheck.Infrastructure.Identity;
using AzubiGehaltsCheck.Infrastructure.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Moq;
using AuditLoggerImpl = AzubiGehaltsCheck.Infrastructure.Audit.AuditLogger;

namespace AzubiGehaltsCheck.Tests.Unit.Support;

internal static class TestHelpers
{
    /// <summary>UserManager-Mock, dessen GetUserId(User) den übergebenen Wert liefert.</summary>
    public static Mock<UserManager<ApplicationUser>> UserManager(string? userId)
    {
        var manager = new Mock<UserManager<ApplicationUser>>(
            Mock.Of<IUserStore<ApplicationUser>>(),
            null!, null!, null!, null!, null!, null!, null!, null!);

        manager.Setup(m => m.GetUserId(It.IsAny<ClaimsPrincipal>())).Returns(userId);
        return manager;
    }

    public static ClaimsPrincipal Principal(
        string? userId = TestDatabase.UserId,
        string? email = "user@example.com",
        params string[] roles)
    {
        var claims = new List<Claim>();
        if (userId is not null) claims.Add(new Claim(ClaimTypes.NameIdentifier, userId));
        if (email is not null) claims.Add(new Claim(ClaimTypes.Email, email));
        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));
        return new ClaimsPrincipal(new ClaimsIdentity(claims, authenticationType: "Test"));
    }

    /// ControllerBase braucht einen HttpContext (Cookies, User).
    public static void Attach(ControllerBase controller, ClaimsPrincipal? user = null, string? cookies = null)
    {
        var httpContext = new DefaultHttpContext
        {
            User = user ?? Principal()
        };
        if (cookies is not null) httpContext.Request.Headers.Cookie = cookies;

        controller.ControllerContext = new ControllerContext { HttpContext = httpContext };
    }

    public static string SetCookieHeader(ControllerBase controller) =>
        controller.Response.Headers.SetCookie.ToString();

    /// Echtes Audit-Protokoll auf der Testdatenbank.
    public static IAuditLogger AuditLogger(ApplicationDbContext context) =>
        new AuditLoggerImpl(context);

    /// Echter AutoMapper mit dem Produktionsprofil; prüft dabei auch die Konfiguration.
    public static IMapper Mapper()
    {
        var configuration = new MapperConfiguration(
            cfg => cfg.AddProfile<MappingProfile>(),
            NullLoggerFactory.Instance);
        configuration.AssertConfigurationIsValid();
        return configuration.CreateMapper();
    }

    public static Mock<SignInManager<ApplicationUser>> SignInManager(UserManager<ApplicationUser> userManager) =>
        new(
            userManager,
            Mock.Of<IHttpContextAccessor>(),
            Mock.Of<IUserClaimsPrincipalFactory<ApplicationUser>>(),
            Options.Create(new IdentityOptions()),
            Mock.Of<ILogger<SignInManager<ApplicationUser>>>(),
            Mock.Of<IAuthenticationSchemeProvider>(),
            Mock.Of<IUserConfirmation<ApplicationUser>>());
}

/// <summary>Token-Ausstellung ohne echten JWT-Schlüssel.</summary>
internal sealed class FakeJwtTokenService : IJwtTokenService
{
    public Task<(string Token, DateTimeOffset ExpiresAtUtc)> CreateAccessTokenAsync(ApplicationUser user) =>
        Task.FromResult<(string, DateTimeOffset)>(($"access-token-for-{user.Id}", DateTimeOffset.UtcNow.AddMinutes(15)));
}
