namespace AzubiGehaltsCheck.Domain.Entities;

/// <summary>
/// Eine Bedingung einer Leistung, z. B. "Age LessThan 25".
/// Eine Leistung passt nur, wenn ALLE ihre Regeln erfüllt sind.
/// </summary>
public class Rule
{
    public int Id { get; set; }
    public int BenefitId { get; set; }
    public Benefit? Benefit { get; set; }

    public RuleField Field { get; set; }
    public RuleOperator Operator { get; set; }
    /// <summary>Vergleichswert als Text, z. B. "25", "true" oder "InCompany".</summary>
    public string Value { get; set; } = string.Empty;
}

/// <summary>Felder aus dem Fragebogen, auf die sich eine Regel beziehen kann.</summary>
public enum RuleField
{
    Age,
    TrainingType,
    GrossSalary,
    LivesWithParents,
    CommuteKm,
    PreviousQualification,
    IsMarried,
    ChildrenInHousehold
}

/// <summary>Vergleichsoperatoren für Regeln.</summary>
public enum RuleOperator
{
    Equal,
    NotEqual,
    LessThan,
    LessThanOrEqual,
    GreaterThan,
    GreaterThanOrEqual
}