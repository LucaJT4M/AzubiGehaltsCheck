using System.ComponentModel.DataAnnotations;
using System.Reflection;
using AzubiGehaltsCheck.Api.Controllers;
using AzubiGehaltsCheck.Api.DTOs;
using AzubiGehaltsCheck.Api.DTOs.Auth;
using AzubiGehaltsCheck.Domain.Check;
using AzubiGehaltsCheck.Domain.Entities;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;

namespace AzubiGehaltsCheck.Tests.Unit.Validation;

/// <summary>
/// Prüft die DataAnnotations der Request-Modelle. Die Modelle sind bewusst Klassen mit
/// Properties: MVC und Swagger lesen die Metadaten dort, und der Record-Fallstrick
/// (Validierung am Property statt am Konstruktorparameter) kann nicht auftreten.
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
    public void CheckRequest_Rejects_Out_Of_Range_And_Unknown_Enum_Values()
    {
        var request = new CheckRequest
        {
            BirthYear = 1800,
            TrainingType = (TrainingType)99,
            GrossSalary = -1m,
            LivesWithParents = false,
            CommuteKm = -1m,
            PreviousQualification = false,
            IsMarried = false,
            ChildrenInHousehold = false,
        };

        Validate(request).Should().NotBeEmpty();
    }

    [Fact]
    public void CheckRequest_Accepts_Valid_Values()
    {
        var request = new CheckRequest
        {
            BirthYear = 2006,
            TrainingType = TrainingType.InCompany,
            GrossSalary = 900m,
            LivesWithParents = false,
            CommuteKm = 12.5m,
            PreviousQualification = false,
            IsMarried = false,
            ChildrenInHousehold = false,
        };

        Validate(request).Should().BeEmpty();
    }

    [Fact]
    public void RegisterRequest_Rejects_Invalid_Email_And_Short_Password()
    {
        Validate(new RegisterRequest { Email = "keine-email", Password = "kurz" })
            .Should().NotBeEmpty();
    }

    [Fact]
    public void LoginRequest_Rejects_Overlong_Input()
    {
        Validate(new LoginRequest
        {
            Email = new string('a', 300),
            Password = new string('b', 500),
        }).Should().NotBeEmpty();
    }

    [Fact]
    public void UpdateProfileRequest_Rejects_Out_Of_Range_Values()
    {
        var request = new UpdateProfileRequest
        {
            YearBorn = 1200,
            TrainingType = (TrainingType)42,
            GrossSalary = -5m,
            LivesWithParents = null,
            CommuteKm = -1m,
            PreviousQualification = null,
            IsMarried = null,
            ChildrenInHousehold = null,
        };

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

    /// <summary>
    /// MVC validiert bei Records die Konstruktorparameter und wirft, sobald ein
    /// Validierungsattribut am Property hängt (500 auf /api/Check). Der Test prüft alle
    /// Parameter der Controller-Aktionen – auch implizit (ohne [FromBody]) gebundene Modelle.
    /// </summary>
    [Fact]
    public void Controller_Parameters_Do_Not_Carry_Validation_Metadata_On_Record_Properties()
    {
        var parameterTypes = typeof(CheckController).Assembly.GetTypes()
            .Where(type => typeof(ControllerBase).IsAssignableFrom(type) && !type.IsAbstract)
            .SelectMany(type => type.GetMethods(
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly))
            .SelectMany(method => method.GetParameters())
            .Select(parameter => parameter.ParameterType)
            .Distinct();

        var offenders = parameterTypes
            .Where(IsRecord)
            .Where(type => type.GetProperties().Any(property =>
                property.GetCustomAttributes<ValidationAttribute>().Any()))
            .Select(type => type.Name);

        offenders.Should().BeEmpty(
            "bei Records prüft MVC die Konstruktorparameter; Attribute am Property lösen " +
            "eine InvalidOperationException aus");
    }

    private static bool IsRecord(Type type) =>
        type.GetProperty(
            "EqualityContract",
            BindingFlags.Instance | BindingFlags.NonPublic) is not null;
}
