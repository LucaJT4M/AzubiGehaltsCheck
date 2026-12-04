using System.Globalization;
using AzubiGehaltsCheck.Domain.Check;
using AzubiGehaltsCheck.Domain.Entities;

namespace AzubiGehaltsCheck.Api.Validation;

/// <summary>
/// Prüft, ob ein Regelwert zum gewählten Feld passt (Whitelist statt Freitext).
/// Eine Regel wie "Alter LessThan abc" wird dadurch schon beim Anlegen abgelehnt
/// und nicht erst bei der Auswertung stillschweigend als "nicht erfüllt" behandelt.
/// </summary>
public static class RuleValueValidator
{
    public static bool IsValid(RuleField field, string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > 100)
        {
            return false;
        }

        var trimmed = value.Trim();

        return field switch
        {
            RuleField.Age or RuleField.GrossSalary or RuleField.CommuteKm =>
                decimal.TryParse(trimmed, NumberStyles.Float, CultureInfo.InvariantCulture, out _),
            RuleField.LivesWithParents or RuleField.PreviousQualification or
                RuleField.IsMarried or RuleField.ChildrenInHousehold =>
                bool.TryParse(trimmed, out _),
            RuleField.TrainingType =>
                Enum.TryParse<TrainingType>(trimmed, ignoreCase: true, out var trainingType)
                && Enum.IsDefined(trainingType),
            _ => false
        };
    }

    /// <summary>
    /// Boolesche und textuelle Felder kennen nur "gleich"/"ungleich";
    /// Größenvergleiche werden von der Auswertung nicht unterstützt.
    /// </summary>
    public static bool IsOperatorAllowed(RuleField field, RuleOperator ruleOperator) =>
        field switch
        {
            RuleField.LivesWithParents or RuleField.PreviousQualification or
                RuleField.IsMarried or RuleField.ChildrenInHousehold or RuleField.TrainingType =>
                ruleOperator is RuleOperator.Equal or RuleOperator.NotEqual,
            _ => true
        };
}
