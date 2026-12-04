using AzubiGehaltsCheck.Api.Controllers;
using AzubiGehaltsCheck.Api.DTOs;
using AzubiGehaltsCheck.Domain.Entities;
using AzubiGehaltsCheck.Infrastructure.Identity;
using AzubiGehaltsCheck.Tests.Unit.Support;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Moq;

namespace AzubiGehaltsCheck.Tests.Unit.Controllers;

public class AdminBenefitControllerTests : IDisposable
{
    private readonly TestDatabase _db = new();

    public void Dispose() => _db.Dispose();

    private AdminBenefitController CreateController(string? userId = TestDatabase.UserId)
    {
        var controller = new AdminBenefitController(
            _db.Context,
            TestHelpers.UserManager(userId).Object,
            TestHelpers.Mapper(),
            TestHelpers.AuditLogger(_db.Context));
        TestHelpers.Attach(controller, TestHelpers.Principal(userId, roles: ["Admin"]));
        return controller;
    }

    private static BenefitPostDTO NewBenefit(string name = "Wohngeld") => new()
    {
        Name = name,
        Description = "Zuschuss zur Miete",
        ApplicationUrl = "https://example.org/antrag",
        Source = "https://example.org/quelle",
        ValidUntil = new DateOnly(2027, 12, 31),
        IsActive = false
    };

    private static BenefitUpdateDTO UpdatedBenefit(int id, string name = "Wohngeld neu") => new()
    {
        Id = id,
        Name = name,
        Description = "Neue Beschreibung",
        ApplicationUrl = "https://example.org/neu",
        Source = "https://example.org/neue-quelle",
        ValidFrom = new DateOnly(2027, 1, 1),
        ValidUntil = null,
        IsActive = true
    };

    [Fact]
    public async Task GetAllBenefits_Returns_Unauthorized_Without_User()
    {
        var result = await CreateController(null).GetAllBenefits(CancellationToken.None);

        result.Result.Should().BeOfType<UnauthorizedResult>();
    }

    [Fact]
    public async Task GetAllBenefits_Returns_Active_And_Inactive_Benefits()
    {
        _db.SeedBenefit(b => b.Name = "Aktiv");
        _db.SeedBenefit(b =>
        {
            b.Name = "Inaktiv";
            b.IsActive = false;
        });

        var result = await CreateController().GetAllBenefits(CancellationToken.None);

        var value = result.Result.Should().BeOfType<OkObjectResult>().Subject
            .Value.Should().BeAssignableTo<IEnumerable<AdminBenefitDto>>().Subject;
        value.Select(b => b.Name).Should().BeEquivalentTo(["Aktiv", "Inaktiv"]);
    }

    [Fact]
    public async Task GetAllBenefits_Includes_Status_And_Rules()
    {
        _db.SeedBenefit(b =>
        {
            b.Name = "Kindergeld";
            b.IsActive = false;
            b.Rules = [new Rule { Field = RuleField.Age, Operator = RuleOperator.LessThan, Value = "25" }];
        });

        var result = await CreateController().GetAllBenefits(CancellationToken.None);

        var benefit = result.Result.Should().BeOfType<OkObjectResult>().Subject
            .Value.Should().BeAssignableTo<IEnumerable<AdminBenefitDto>>().Subject.Single();
        benefit.IsActive.Should().BeFalse();
        benefit.Rules.Should().ContainSingle(r =>
            r.Field == RuleField.Age && r.Operator == RuleOperator.LessThan && r.Value == "25");
    }

    [Fact]
    public async Task CreateBenefit_Returns_Unauthorized_Without_User()
    {
        var result = await CreateController(null).CreateBenefit(NewBenefit(), CancellationToken.None);

        result.Should().BeOfType<UnauthorizedResult>();
    }

    [Fact]
    public async Task CreateBenefit_Persists_The_Benefit()
    {
        var result = await CreateController().CreateBenefit(NewBenefit(), CancellationToken.None);

        result.Should().BeOfType<NoContentResult>();

        await using var check = _db.CreateContext();
        var saved = await check.Benefits.SingleAsync();
        saved.Name.Should().Be("Wohngeld");
        saved.Description.Should().Be("Zuschuss zur Miete");
        saved.ApplicationUrl.Should().Be("https://example.org/antrag");
        saved.Source.Should().Be("https://example.org/quelle");
        saved.ValidUntil.Should().Be(new DateOnly(2027, 12, 31));
        saved.IsActive.Should().BeFalse();
        saved.ValidFrom.Should().Be(DateOnly.FromDateTime(DateTime.UtcNow));
        saved.Rules.Should().BeEmpty();

        // Admin-Änderung wird auditiert (Projektplan 5.3).
        _db.Context.AuditLogs.Should().ContainSingle(a =>
            a.Action == AuditAction.AdminCreate && a.Successfull);
    }

    [Fact]
    public async Task UpdateBenefit_Returns_Unauthorized_Without_User()
    {
        var result = await CreateController(null).UpdateBenefit(1, UpdatedBenefit(1), CancellationToken.None);

        result.Should().BeOfType<UnauthorizedResult>();
    }

    [Fact]
    public async Task UpdateBenefit_Returns_NotFound_For_Unknown_Id()
    {
        var result = await CreateController().UpdateBenefit(999, UpdatedBenefit(999), CancellationToken.None);

        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task UpdateBenefit_Persists_The_New_Values()
    {
        var benefit = _db.SeedBenefit(b => b.Name = "Alt");

        var result = await CreateController().UpdateBenefit(benefit.Id, UpdatedBenefit(benefit.Id), CancellationToken.None);

        result.Should().BeOfType<NoContentResult>();

        await using var check = _db.CreateContext();
        var saved = await check.Benefits.SingleAsync(b => b.Id == benefit.Id);
        saved.Name.Should().Be("Wohngeld neu");
        saved.Description.Should().Be("Neue Beschreibung");
        saved.ApplicationUrl.Should().Be("https://example.org/neu");
        saved.Source.Should().Be("https://example.org/neue-quelle");
        saved.ValidFrom.Should().Be(new DateOnly(2027, 1, 1));
        saved.ValidUntil.Should().BeNull();
        saved.IsActive.Should().BeTrue();
    }

    [Fact]
    public async Task DeleteBenefit_Returns_Unauthorized_Without_User()
    {
        var result = await CreateController(null).DeleteBenefit(1, CancellationToken.None);

        result.Should().BeOfType<UnauthorizedResult>();
    }

    [Fact]
    public async Task DeleteBenefit_Returns_NotFound_For_Unknown_Id()
    {
        var result = await CreateController().DeleteBenefit(999, CancellationToken.None);

        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task DeleteBenefit_Removes_The_Benefit()
    {
        var benefit = _db.SeedBenefit();

        var result = await CreateController().DeleteBenefit(benefit.Id, CancellationToken.None);

        result.Should().BeOfType<NoContentResult>();

        await using var check = _db.CreateContext();
        (await check.Benefits.CountAsync()).Should().Be(0);
    }
}
