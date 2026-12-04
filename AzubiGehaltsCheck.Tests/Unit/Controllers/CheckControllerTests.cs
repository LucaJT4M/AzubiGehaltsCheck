using AzubiGehaltsCheck.Api.Controllers;
using AzubiGehaltsCheck.Api.DTOs;
using AzubiGehaltsCheck.Domain.Check;
using AzubiGehaltsCheck.Domain.Entities;
using AzubiGehaltsCheck.Tests.Unit.Support;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;

namespace AzubiGehaltsCheck.Tests.Unit.Controllers;

public class CheckControllerTests : IDisposable
{
    private readonly TestDatabase _db = new();

    public void Dispose() => _db.Dispose();

    private CheckController CreateController() => new(_db.Context);

    private static CheckRequest Input(
        TrainingType trainingType = TrainingType.InCompany,
        decimal grossSalary = 900m) =>
        new()
        {
            BirthYear = 2005,
            TrainingType = trainingType,
            GrossSalary = grossSalary,
            LivesWithParents = false,
            CommuteKm = 10m,
            PreviousQualification = false,
            IsMarried = false,
            ChildrenInHousehold = false,
        };

    private void AddRule(Benefit benefit, RuleField field, RuleOperator op, string value)
    {
        _db.Context.Rules.Add(new Rule
        {
            BenefitId = benefit.Id,
            Field = field,
            Operator = op,
            Value = value
        });
        _db.Context.SaveChanges();
    }

    private static IEnumerable<BenefitMatchDto> Matches(ActionResult<IEnumerator<BenefitMatchDto>> result) =>
        result.Result.Should().BeOfType<OkObjectResult>().Subject
            .Value.Should().BeAssignableTo<IEnumerable<BenefitMatchDto>>().Subject;

    [Fact]
    public async Task Check_Returns_Benefit_Whose_Rules_All_Match()
    {
        var benefit = _db.SeedBenefit(b => b.Name = "BAB");
        AddRule(benefit, RuleField.TrainingType, RuleOperator.Equal, "InCompany");

        var result = await CreateController().CheckForBenefitWithoutSaving(Input(), CancellationToken.None);

        Matches(result).Should().ContainSingle()
            .Which.Name.Should().Be("BAB");
    }

    [Fact]
    public async Task Check_Excludes_Benefit_When_A_Rule_Does_Not_Match()
    {
        var benefit = _db.SeedBenefit(b => b.Name = "BAB");
        AddRule(benefit, RuleField.GrossSalary, RuleOperator.LessThanOrEqual, "800");

        var result = await CreateController().CheckForBenefitWithoutSaving(Input(grossSalary: 900m), CancellationToken.None);

        Matches(result).Should().BeEmpty();
    }

    [Fact]
    public async Task Check_Excludes_Inactive_Benefits()
    {
        var benefit = _db.SeedBenefit(b =>
        {
            b.Name = "Inaktiv";
            b.IsActive = false;
        });
        AddRule(benefit, RuleField.TrainingType, RuleOperator.Equal, "InCompany");

        var result = await CreateController().CheckForBenefitWithoutSaving(Input(), CancellationToken.None);

        Matches(result).Should().BeEmpty();
    }

    [Fact]
    public async Task Check_Returns_Source_And_Validity_Of_Each_Match()
    {
        var benefit = _db.SeedBenefit(b =>
        {
            b.Name = "BAB";
            b.Source = "https://example.org/quelle";
            b.ValidFrom = new DateOnly(2026, 1, 1);
            b.ValidUntil = new DateOnly(2027, 12, 31);
        });
        AddRule(benefit, RuleField.TrainingType, RuleOperator.Equal, "InCompany");

        var result = await CreateController().CheckForBenefitWithoutSaving(Input(), CancellationToken.None);

        var match = Matches(result).Should().ContainSingle().Subject;
        match.Source.Should().Be("https://example.org/quelle");
        match.ValidFrom.Should().Be(new DateOnly(2026, 1, 1));
        match.ValidUntil.Should().Be(new DateOnly(2027, 12, 31));
    }
}
