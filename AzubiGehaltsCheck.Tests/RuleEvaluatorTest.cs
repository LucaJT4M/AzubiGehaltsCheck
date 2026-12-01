using AzubiGehaltsCheck.Domain.Check;
using AzubiGehaltsCheck.Domain.Entities;
using FluentAssertions;

namespace AzubiGehaltsCheck.Tests.Unit;

/// Unit-Tests für die Regelprüfung inkl. Grenzwerte
public class RuleEvaluatorTests
{
    // Fester Stichtag, damit die Tests in jedem Jahr gleich laufen
    private static readonly DateOnly ReferenceDate = new(2026, 10, 30);

    private static CheckInput CreateInput(
        int birthYear = 2005,
        TrainingType trainingType = TrainingType.InCompany,
        decimal grossSalary = 900m,
        bool livesWithParents = false,
        decimal commuteKm = 10m,
        bool previousQualification = false,
        bool isMarried = false,
        bool childrenInHousehold = false) =>
        new(birthYear, trainingType, grossSalary, livesWithParents, commuteKm,
            previousQualification, isMarried, childrenInHousehold);

    private static Rule CreateRule(RuleField field, RuleOperator op, string value) =>
        new() { Field = field, Operator = op, Value = value };

    private static Benefit CreateBenefit(params Rule[] rules) => new()
    {
        Name = "Test",
        Description = "Test",
        ApplicationUrl = "https://example.org",
        Source = "Test",
        ValidFrom = new DateOnly(2026, 1, 1),
        Rules = rules.ToList()
    };

    // Grenzwerte Alter (z. B. Kindergeld: unter 25)

    [Theory]
    [InlineData(2002, true)]  // 24 Jahre
    [InlineData(2001, false)] // genau 25 Jahre – Grenze
    [InlineData(2000, false)] // 26 Jahre
    public void Age_LessThan_25(int birthYear, bool expected)
    {
        var rule = CreateRule(RuleField.Age, RuleOperator.LessThan, "25");

        RuleEvaluator.IsSatisfied(rule, CreateInput(birthYear: birthYear), ReferenceDate)
            .Should().Be(expected);
    }

    // Grenzwerte Arbeitsweg

    [Theory]
    [InlineData(0.0, false)]
    [InlineData(0.1, true)]
    [InlineData(50.0, true)]
    public void CommuteKm_GreaterThan_0(double km, bool expected)
    {
        var rule = CreateRule(RuleField.CommuteKm, RuleOperator.GreaterThan, "0");

        RuleEvaluator.IsSatisfied(rule, CreateInput(commuteKm: (decimal)km), ReferenceDate)
            .Should().Be(expected);
    }

    [Fact]
    public void Decimal_value_with_dot_is_parsed_culture_independent()
    {
        var rule = CreateRule(RuleField.CommuteKm, RuleOperator.LessThan, "0.5");

        RuleEvaluator.IsSatisfied(rule, CreateInput(commuteKm: 0.4m), ReferenceDate)
            .Should().BeTrue();
    }

    // Bool und Text

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void LivesWithParents_Equal_false(bool livesWithParents, bool expected)
    {
        var rule = CreateRule(RuleField.LivesWithParents, RuleOperator.Equal, "false");

        RuleEvaluator.IsSatisfied(rule, CreateInput(livesWithParents: livesWithParents), ReferenceDate)
            .Should().Be(expected);
    }

    [Theory]
    [InlineData(TrainingType.InCompany, true)]
    [InlineData(TrainingType.SchoolBased, false)]
    public void TrainingType_comparison_ignores_case(TrainingType trainingType, bool expected)
    {
        var rule = CreateRule(RuleField.TrainingType, RuleOperator.Equal, "incompany");

        RuleEvaluator.IsSatisfied(rule, CreateInput(trainingType: trainingType), ReferenceDate)
            .Should().Be(expected);
    }

    // Ungültige Regeln 

    [Fact]
    public void Invalid_number_value_is_not_satisfied()
    {
        var rule = CreateRule(RuleField.Age, RuleOperator.LessThan, "abc");

        RuleEvaluator.IsSatisfied(rule, CreateInput(), ReferenceDate).Should().BeFalse();
    }

    [Fact]
    public void LessThan_on_bool_is_not_satisfied()
    {
        var rule = CreateRule(RuleField.LivesWithParents, RuleOperator.LessThan, "true");

        RuleEvaluator.IsSatisfied(rule, CreateInput(), ReferenceDate).Should().BeFalse();
    }

    // ---------- Mehrere Regeln (UND) ----------

    [Fact]
    public void Benefit_matches_only_if_all_rules_are_satisfied()
    {
        var benefit = CreateBenefit(
            CreateRule(RuleField.TrainingType, RuleOperator.Equal, "InCompany"),
            CreateRule(RuleField.LivesWithParents, RuleOperator.Equal, "false"));

        RuleEvaluator.FindMatchingBenefits([benefit], CreateInput(livesWithParents: false), ReferenceDate)
            .Should().ContainSingle();
        RuleEvaluator.FindMatchingBenefits([benefit], CreateInput(livesWithParents: true), ReferenceDate)
            .Should().BeEmpty();
    }

    // ---------- Gültigkeit ----------

    [Fact]
    public void Inactive_benefit_is_not_available()
    {
        var benefit = CreateBenefit();
        benefit.IsActive = false;

        RuleEvaluator.IsAvailable(benefit, ReferenceDate).Should().BeFalse();
    }

    [Theory]
    [InlineData(0, true)]   // ValidUntil = Stichtag → noch gültig
    [InlineData(-1, false)] // ValidUntil = gestern → abgelaufen
    public void ValidUntil_boundary(int dayOffset, bool expected)
    {
        var benefit = CreateBenefit();
        benefit.ValidUntil = ReferenceDate.AddDays(dayOffset);

        RuleEvaluator.IsAvailable(benefit, ReferenceDate).Should().Be(expected);
    }

    [Fact]
    public void Benefit_with_future_ValidFrom_is_not_available_yet()
    {
        var benefit = CreateBenefit();
        benefit.ValidFrom = ReferenceDate.AddDays(1);

        RuleEvaluator.IsAvailable(benefit, ReferenceDate).Should().BeFalse();
    }
}