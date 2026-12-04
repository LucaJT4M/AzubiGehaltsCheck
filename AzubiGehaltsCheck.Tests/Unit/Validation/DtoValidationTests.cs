using System.ComponentModel.DataAnnotations;
using AzubiGehaltsCheck.Api.DTOs;
using AzubiGehaltsCheck.Api.DTOs.Auth;
using AzubiGehaltsCheck.Domain.Check;
using AzubiGehaltsCheck.Domain.Entities;
using FluentAssertions;

namespace AzubiGehaltsCheck.Tests.Unit.Validation;

/// <summary>
/// DataAnnotations auf Records landen standardmäßig am Konstruktorparameter, nicht am
/// Property. Diese Tests stellen sicher, dass die API-Validierung die Werte wirklich prüft.
/// </summary>
public class DtoValidationTests
{
    private static List<ValidationResult> Validate(object instance)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(
            instance,
            new ValidationContext(instance),
            results,
            validateAllProperties: true);
        return results;
    }

    [Fact]
    public void CheckInput_Rejects_Out_Of_Range_And_Unknown_Enum_Values()
    {
        var input = new CheckInput(
            BirthYear: 1800,
            TrainingType: (TrainingType)99,
            GrossSalary: -1m,
            LivesWithParents: false,
            CommuteKm: -1m,
            PreviousQualification: false,
            IsMarried: false,
            ChildrenInHousehold: false);

        Validate(input).Should().NotBeEmpty();
    }

    [Fact]
    public void CheckInput_Accepts_Valid_Values()
    {
        var input = new CheckInput(2006, TrainingType.InCompany, 900m, false, 12.5m, false, false, false);

        Validate(input).Should().BeEmpty();
    }

    [Fact]
    public void RegisterRequest_Rejects_Invalid_Email_And_Short_Password()
    {
        Validate(new RegisterRequest("keine-email", "kurz")).Should().NotBeEmpty();
    }

    [Fact]
    public void LoginRequest_Rejects_Overlong_Input()
    {
        Validate(new LoginRequest(new string('a', 300), new string('b', 500)))
            .Should().NotBeEmpty();
    }

    [Fact]
    public void UpdateProfileRequest_Rejects_Out_Of_Range_Values()
    {
        var request = new UpdateProfileRequest(
            YearBorn: 1200,
            TrainingType: (TrainingType)42,
            GrossSalary: -5m,
            LivesWithParents: null,
            CommuteKm: -1m,
            PreviousQualification: null,
            IsMarried: null,
            ChildrenInHousehold: null);

        Validate(request).Should().NotBeEmpty();
    }

    [Fact]
    public void BenefitPostDTO_Rejects_Non_Http_Links()
    {
        var benefit = new BenefitPostDTO
        {
            Name = "BAB",
            Description = "Beschreibung",
            ApplicationUrl = "javascript:alert(1)",
            Source = "data:text/html;base64,AAAA"
        };

        Validate(benefit).Should().NotBeEmpty();
    }

    [Fact]
    public void BenefitUpdateDTO_Rejects_An_End_Date_Before_The_Start_Date()
    {
        var benefit = new BenefitUpdateDTO
        {
            Id = 1,
            Name = "BAB",
            Description = "Beschreibung",
            ApplicationUrl = "https://example.org/antrag",
            Source = "https://example.org/quelle",
            ValidFrom = new DateOnly(2026, 6, 1),
            ValidUntil = new DateOnly(2026, 1, 1)
        };

        Validate(benefit).Should().Contain(result => result.MemberNames.Contains(nameof(BenefitUpdateDTO.ValidUntil)));
    }

    [Fact]
    public void RulePostDTO_Rejects_A_Value_That_Does_Not_Fit_The_Field()
    {
        var rule = new RulePostDTO
        {
            Field = RuleField.Age,
            Operator = RuleOperator.LessThan,
            Value = "25; DROP TABLE Users"
        };

        Validate(rule).Should().Contain(result => result.MemberNames.Contains(nameof(RulePostDTO.Value)));
    }

    [Fact]
    public void RulePostDTO_Rejects_An_Unsupported_Operator()
    {
        var rule = new RulePostDTO
        {
            Field = RuleField.LivesWithParents,
            Operator = RuleOperator.GreaterThan,
            Value = "true"
        };

        Validate(rule).Should().Contain(result => result.MemberNames.Contains(nameof(RulePostDTO.Operator)));
    }

    [Fact]
    public void PostResult_Rejects_Text_That_Is_Not_Json()
    {
        var result = new PostResult { Inputs = "kein json", SearchOutputs = "{}" };

        Validate(result).Should().Contain(validationResult =>
            validationResult.MemberNames.Contains(nameof(PostResult.Inputs)));
    }
}
