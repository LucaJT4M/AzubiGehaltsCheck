using AzubiGehaltsCheck.Api.Controllers;
using AzubiGehaltsCheck.Api.DTOs;
using AzubiGehaltsCheck.Infrastructure.Data;
using AzubiGehaltsCheck.Tests.Unit.Support;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AzubiGehaltsCheck.Tests.Unit.Controllers;

public class AdminSeedControllerTests : IDisposable
{
    private readonly TestDatabase _db = new();

    public void Dispose() => _db.Dispose();

    private AdminSeedController CreateController(string? userId = TestDatabase.UserId)
    {
        var controller = new AdminSeedController(
            _db.Context,
            TestHelpers.UserManager(userId).Object,
            TestHelpers.AuditLogger(_db.Context));
        TestHelpers.Attach(controller, TestHelpers.Principal(userId, roles: ["Admin"]));
        return controller;
    }

    private static SeedResult Payload(IActionResult result) =>
        result.Should().BeOfType<OkObjectResult>().Subject
            .Value.Should().BeAssignableTo<SeedResult>().Subject;

    [Fact]
    public async Task Seed_Writes_Startdata_Into_An_Empty_Database()
    {
        _db.SeedUser();

        var result = await CreateController().Seed(CancellationToken.None);

        var payload = Payload(result);
        payload.Seeded.Should().BeTrue();
        payload.BenefitCount.Should().Be(DbSeeder.CreateBenefits().Count);

        await using var check = _db.CreateContext();
        (await check.Benefits.CountAsync()).Should().Be(payload.BenefitCount);
        (await check.Rules.CountAsync()).Should().BeGreaterThan(0);
        (await check.AuditLogs.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task Seed_Keeps_Existing_Benefits_Untouched()
    {
        _db.SeedUser();
        _db.SeedBenefit(b => b.Name = "Eigene Leistung");

        var result = await CreateController().Seed(CancellationToken.None);

        var payload = Payload(result);
        payload.Seeded.Should().BeFalse();
        payload.BenefitCount.Should().Be(1);

        await using var check = _db.CreateContext();
        var benefit = await check.Benefits.SingleAsync();
        benefit.Name.Should().Be("Eigene Leistung");
    }

    [Fact]
    public async Task Seed_Returns_Unauthorized_Without_User()
    {
        var result = await CreateController(null).Seed(CancellationToken.None);

        result.Should().BeOfType<UnauthorizedResult>();
    }
}
