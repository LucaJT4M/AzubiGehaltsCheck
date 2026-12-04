using AzubiGehaltsCheck.Api.Controllers;
using AzubiGehaltsCheck.Api.DTOs;
using AzubiGehaltsCheck.Domain.Entities;
using AzubiGehaltsCheck.Tests.Unit.Support;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AzubiGehaltsCheck.Tests.Unit.Controllers;

public class AdminWipeControllerTests : IDisposable
{
    private readonly TestDatabase _db = new();

    public void Dispose() => _db.Dispose();

    private AdminWipeController CreateController(string? userId = TestDatabase.UserId)
    {
        var controller = new AdminWipeController(
            _db.Context,
            TestHelpers.UserManager(userId).Object,
            TestHelpers.AuditLogger(_db.Context));
        TestHelpers.Attach(controller, TestHelpers.Principal(userId, roles: ["Admin"]));
        return controller;
    }

    private static WipeResult Payload(IActionResult result) =>
        result.Should().BeOfType<OkObjectResult>().Subject
            .Value.Should().BeAssignableTo<WipeResult>().Subject;

    private void SeedBenefitWithRule()
    {
        var benefit = _db.SeedBenefit();
        _db.Context.Rules.Add(new Rule
        {
            BenefitId = benefit.Id,
            Field = RuleField.Age,
            Operator = RuleOperator.LessThan,
            Value = "25"
        });
        _db.Context.SaveChanges();
        _db.Context.ChangeTracker.Clear();
    }

    [Fact]
    public async Task Wipe_Deletes_All_Benefits_And_Rules()
    {
        _db.SeedUser();
        SeedBenefitWithRule();

        var result = await CreateController().Wipe(CancellationToken.None);

        var payload = Payload(result);
        payload.BenefitCount.Should().Be(1);
        payload.RuleCount.Should().Be(1);

        await using var check = _db.CreateContext();
        (await check.Benefits.CountAsync()).Should().Be(0);
        (await check.Rules.CountAsync()).Should().Be(0);
        (await check.AuditLogs.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task Wipe_Leaves_User_Data_Untouched()
    {
        _db.SeedUser();
        _db.SeedProfile();
        _db.SeedResult();
        SeedBenefitWithRule();

        var result = await CreateController().Wipe(CancellationToken.None);

        result.Should().BeOfType<OkObjectResult>();

        await using var check = _db.CreateContext();
        (await check.Benefits.CountAsync()).Should().Be(0);
        (await check.Rules.CountAsync()).Should().Be(0);
        (await check.Users.CountAsync()).Should().Be(1);
        (await check.Profiles.CountAsync()).Should().Be(1);
        (await check.Results.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task Wipe_On_Empty_Database_Returns_Zero()
    {
        _db.SeedUser();

        var result = await CreateController().Wipe(CancellationToken.None);

        var payload = Payload(result);
        payload.BenefitCount.Should().Be(0);
        payload.RuleCount.Should().Be(0);
    }

    [Fact]
    public async Task Wipe_Returns_Unauthorized_Without_User()
    {
        var result = await CreateController(null).Wipe(CancellationToken.None);

        result.Should().BeOfType<UnauthorizedResult>();
    }
}
