using AzubiGehaltsCheck.Domain.Check;
using AzubiGehaltsCheck.Infrastructure.Data;
using AzubiGehaltsCheck.Tests.Unit.Support;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace AzubiGehaltsCheck.Tests.Unit;

/// Prüft die Startdaten: werden sie geschrieben, und liefern sie mit dem
/// RuleEvaluator für typische Azubis die erwarteten Leistungen?
public class DbSeederTests
{
    private static readonly DateOnly ReferenceDate = new(2026, 10, 30);

    private static CheckInput CreateInput(
        int birthYear = 2006,
        TrainingType trainingType = TrainingType.InCompany,
        decimal grossSalary = 900m,
        bool livesWithParents = true,
        decimal commuteKm = 12m,
        bool previousQualification = false,
        bool isMarried = false,
        bool childrenInHousehold = false) =>
        new(birthYear, trainingType, grossSalary, livesWithParents, commuteKm,
            previousQualification, isMarried, childrenInHousehold);

    private static List<string> MatchNames(CheckInput input) =>
        RuleEvaluator.FindMatchingBenefits(DbSeeder.CreateBenefits(), input, ReferenceDate)
            .Select(b => b.Name)
            .ToList();

    [Fact]
    public async Task SeedAsync_EmptyDatabase_WritesBenefitsWithRules()
    {
        using var database = new TestDatabase();

        (await DbSeeder.SeedAsync(database.Context)).Should().BeTrue();

        await using var check = database.CreateContext();
        var benefits = await check.Benefits.Include(b => b.Rules).ToListAsync();
        benefits.Should().HaveCount(DbSeeder.CreateBenefits().Count);
        benefits.Should().OnlyContain(b => b.Rules.Count > 0);
    }

    [Fact]
    public async Task SeedAsync_BenefitsAlreadyExist_ChangesNothing()
    {
        using var database = new TestDatabase();
        database.SeedBenefit();

        (await DbSeeder.SeedAsync(database.Context)).Should().BeFalse();

        await using var check = database.CreateContext();
        (await check.Benefits.CountAsync()).Should().Be(1);
    }

    [Fact]
    public void InCompany_LivesWithParents_GetsKindergeldAndFahrtkosten_ButNoBab()
    {
        var names = MatchNames(CreateInput());

        names.Should().BeEquivalentTo("Kindergeld", "Fahrtkosten in der Steuererklärung");
    }

    [Fact]
    public void InCompany_OwnFlat_GetsBab()
    {
        var names = MatchNames(CreateInput(livesWithParents: false));

        names.Should().Contain("Berufsausbildungsbeihilfe (BAB)");
    }

    [Fact]
    public void SchoolBased_GetsSchuelerBafoeg_ButNoBab()
    {
        var names = MatchNames(CreateInput(trainingType: TrainingType.SchoolBased, livesWithParents: false));

        names.Should().Contain("Schüler-BAföG");
        names.Should().NotContain("Berufsausbildungsbeihilfe (BAB)");
    }

    [Theory]
    [InlineData(325, true)]
    [InlineData(325.01, false)]
    public void Geringverdienergrenze_Boundary(decimal grossSalary, bool expected)
    {
        var names = MatchNames(CreateInput(grossSalary: grossSalary));

        names.Contains("Keine Sozialabgaben (Geringverdienergrenze)").Should().Be(expected);
    }

    [Fact]
    public void Age25_NoKindergeld()
    {
        var names = MatchNames(CreateInput(birthYear: 2001));

        names.Should().NotContain("Kindergeld");
    }
}
