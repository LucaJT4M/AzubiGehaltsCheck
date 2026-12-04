using AzubiGehaltsCheck.Api.Validation;
using AzubiGehaltsCheck.Domain.Entities;
using FluentAssertions;

namespace AzubiGehaltsCheck.Tests.Unit.Validation;

public class RuleValueValidatorTests
{
    [Theory]
    [InlineData(RuleField.Age, "25")]
    [InlineData(RuleField.GrossSalary, "900.50")]
    [InlineData(RuleField.CommuteKm, "0")]
    [InlineData(RuleField.LivesWithParents, "true")]
    [InlineData(RuleField.IsMarried, "false")]
    [InlineData(RuleField.TrainingType, "InCompany")]
    [InlineData(RuleField.TrainingType, "schoolbased")]
    public void IsValid_Accepts_Values_That_Match_The_Field_Type(RuleField field, string value)
    {
        RuleValueValidator.IsValid(field, value).Should().BeTrue();
    }

    [Theory]
    [InlineData(RuleField.Age, "25; DROP TABLE Users")]
    [InlineData(RuleField.GrossSalary, "abc")]
    [InlineData(RuleField.CommuteKm, "")]
    [InlineData(RuleField.LivesWithParents, "ja")]
    [InlineData(RuleField.PreviousQualification, "1")]
    [InlineData(RuleField.TrainingType, "Praktikum")]
    [InlineData(RuleField.TrainingType, "99")]
    public void IsValid_Rejects_Values_That_Do_Not_Match_The_Field_Type(RuleField field, string value)
    {
        RuleValueValidator.IsValid(field, value).Should().BeFalse();
    }

    [Theory]
    [InlineData(RuleField.LivesWithParents, RuleOperator.LessThan)]
    [InlineData(RuleField.IsMarried, RuleOperator.GreaterThanOrEqual)]
    [InlineData(RuleField.TrainingType, RuleOperator.GreaterThan)]
    public void IsOperatorAllowed_Rejects_Ordering_Operators_For_Boolean_And_Text_Fields(
        RuleField field, RuleOperator ruleOperator)
    {
        RuleValueValidator.IsOperatorAllowed(field, ruleOperator).Should().BeFalse();
    }

    [Theory]
    [InlineData(RuleField.Age, RuleOperator.LessThanOrEqual)]
    [InlineData(RuleField.GrossSalary, RuleOperator.GreaterThan)]
    [InlineData(RuleField.TrainingType, RuleOperator.Equal)]
    [InlineData(RuleField.LivesWithParents, RuleOperator.NotEqual)]
    public void IsOperatorAllowed_Accepts_Supported_Operators(RuleField field, RuleOperator ruleOperator)
    {
        RuleValueValidator.IsOperatorAllowed(field, ruleOperator).Should().BeTrue();
    }
}
