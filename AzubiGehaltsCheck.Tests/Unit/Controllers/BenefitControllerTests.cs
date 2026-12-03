using AzubiGehaltsCheck.Api.Controllers;
using AzubiGehaltsCheck.Domain.Entities;
using AzubiGehaltsCheck.Tests.Unit.Support;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;

namespace AzubiGehaltsCheck.Tests.Unit.Controllers;

public class BenefitControllerTests : IDisposable
{
    private readonly TestDatabase _db = new();

    public void Dispose() => _db.Dispose();

    private BenefitController CreateController() => new(_db.Context);

    [Fact]
    public async Task GetBenefits_Returns_Only_Active_Benefits()
    {
        _db.SeedBenefit(b => b.Name = "Aktiv 1");
        _db.SeedBenefit(b => b.Name = "Aktiv 2");
        _db.SeedBenefit(b =>
        {
            b.Name = "Inaktiv";
            b.IsActive = false;
        });

        var result = await CreateController().GetBenefits();

        var value = result.Value.Should().BeAssignableTo<IEnumerable<Benefit>>().Subject;
        value.Select(b => b.Name).Should().BeEquivalentTo(["Aktiv 1", "Aktiv 2"]);
    }

    [Fact]
    public async Task GetBenefits_Returns_Empty_List_When_No_Benefit_Is_Active()
    {
        _db.SeedBenefit(b => b.IsActive = false);

        var result = await CreateController().GetBenefits();

        result.Value.Should().BeAssignableTo<IEnumerable<Benefit>>()
            .Which.Should().BeEmpty();
    }
}
