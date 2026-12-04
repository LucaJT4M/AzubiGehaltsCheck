using AzubiGehaltsCheck.Api.Controllers;
using AzubiGehaltsCheck.Api.DTOs;
using AzubiGehaltsCheck.Domain.Entities;
using AzubiGehaltsCheck.Tests.Unit.Support;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AzubiGehaltsCheck.Tests.Unit.Controllers;

public class AdminRulesControllerTests : IDisposable
{
    private readonly TestDatabase _db = new();

    public void Dispose() => _db.Dispose();

    private AdminRulesController CreateController(string? userId = TestDatabase.UserId)
    {
        var controller = new AdminRulesController(
            _db.Context,
            TestHelpers.UserManager(userId).Object,
            TestHelpers.Mapper(),
            TestHelpers.AuditLogger(_db.Context));
        TestHelpers.Attach(controller, TestHelpers.Principal(userId, roles: ["Admin"]));
        return controller;
    }

    private static RulePostDTO NewRule() => new()
    {
        Field = RuleField.Age,
        Operator = RuleOperator.LessThan,
        Value = "25"
    };

    private static RuleUpdateDTO UpdatedRule(int benefitId) => new()
    {
        BenefitId = benefitId,
        Field = RuleField.CommuteKm,
        Operator = RuleOperator.GreaterThan,
        Value = "0"
    };

    [Fact]
    public async Task AddRule_Returns_Unauthorized_Without_User()
    {
        var result = await CreateController(null).AddRule(1, NewRule(), CancellationToken.None);

        result.Should().BeOfType<UnauthorizedResult>();
    }

    [Fact]
    public async Task AddRule_Persists_The_Rule_For_The_Given_Benefit()
    {
        var benefit = _db.SeedBenefit();

        var result = await CreateController().AddRule(benefit.Id, NewRule(), CancellationToken.None);

        result.Should().BeOfType<NoContentResult>();

        await using var check = _db.CreateContext();
        var saved = await check.Rules.SingleAsync();
        saved.BenefitId.Should().Be(benefit.Id);
        saved.Field.Should().Be(RuleField.Age);
        saved.Operator.Should().Be(RuleOperator.LessThan);
        saved.Value.Should().Be("25");
    }

    [Fact]
    public async Task UpdateRule_Returns_Unauthorized_Without_User()
    {
        var result = await CreateController(null).UpdateRule(1, UpdatedRule(1), CancellationToken.None);

        result.Should().BeOfType<UnauthorizedResult>();
    }

    [Fact]
    public async Task UpdateRule_Returns_NotFound_For_Unknown_Id()
    {
        var result = await CreateController().UpdateRule(999, UpdatedRule(1), CancellationToken.None);

        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task UpdateRule_Persists_The_New_Values()
    {
        var benefit = _db.SeedBenefit();
        var otherBenefit = _db.SeedBenefit(b => b.Name = "Andere Leistung");
        var rule = new Rule { BenefitId = benefit.Id, Field = RuleField.Age, Operator = RuleOperator.Equal, Value = "18" };
        _db.Context.Rules.Add(rule);
        _db.Context.SaveChanges();

        var result = await CreateController().UpdateRule(rule.Id, UpdatedRule(otherBenefit.Id), CancellationToken.None);

        result.Should().BeOfType<NoContentResult>();

        await using var check = _db.CreateContext();
        var saved = await check.Rules.SingleAsync(r => r.Id == rule.Id);
        saved.BenefitId.Should().Be(otherBenefit.Id);
        saved.Field.Should().Be(RuleField.CommuteKm);
        saved.Operator.Should().Be(RuleOperator.GreaterThan);
        saved.Value.Should().Be("0");
    }

    [Fact]
    public async Task DeleteRule_Returns_Unauthorized_Without_User()
    {
        var result = await CreateController(null).DeleteRule(1, CancellationToken.None);

        result.Should().BeOfType<UnauthorizedResult>();
    }

    [Fact]
    public async Task DeleteRule_Returns_NotFound_For_Unknown_Id()
    {
        var result = await CreateController().DeleteRule(999, CancellationToken.None);

        result.Should().BeOfType<NotFoundObjectResult>()
            .Which.Value.Should().Be("Rule wasn't found");
    }

    [Fact]
    public async Task DeleteRule_Removes_The_Rule()
    {
        var benefit = _db.SeedBenefit();
        var rule = new Rule { BenefitId = benefit.Id, Field = RuleField.Age, Operator = RuleOperator.LessThan, Value = "25" };
        _db.Context.Rules.Add(rule);
        _db.Context.SaveChanges();

        var result = await CreateController().DeleteRule(rule.Id, CancellationToken.None);

        result.Should().BeOfType<NoContentResult>();

        await using var check = _db.CreateContext();
        (await check.Rules.CountAsync()).Should().Be(0);
    }
}
