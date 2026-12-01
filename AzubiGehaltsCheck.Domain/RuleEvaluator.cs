using System.Globalization;
using AzubiGehaltsCheck.Domain.Entities;

namespace AzubiGehaltsCheck.Domain.Check;


/// Prüft, welche Leistungen zu den Eingaben aus dem Fragebogen passen.
/// Reine Logik ohne Datenbank – dadurch vollständig mit Unit-Tests prüfbar.
public static class RuleEvaluator
{
    /// Gibt alle Leistungen zurück, die am Stichtag gültig sind
    /// und deren Regeln ALLE erfüllt sind.

    public static IReadOnlyList<Benefit> FindMatchingBenefits(
        IEnumerable<Benefit> benefits, CheckInput input, DateOnly referenceDate)
    {
        return [.. benefits
            .Where(b => IsAvailable(b, referenceDate))
            .Where(b => b.Rules.All(r => IsSatisfied(r, input, referenceDate)))];
    }

    /// Aktiv und Stichtag liegt im Gültigkeitszeitraum (Grenzen inklusive)
    public static bool IsAvailable(Benefit benefit, DateOnly referenceDate) =>
        benefit.IsActive
        && benefit.ValidFrom <= referenceDate
        && (benefit.ValidUntil is null || referenceDate <= benefit.ValidUntil);


    /// Alter im Jahr des Stichtags. Da wir aus Datenschutzgründen nur das
    /// Geburtsjahr speichern, kann das echte Alter um bis zu 1 Jahr abweichen.
    public static int CalculateAge(int birthYear, DateOnly referenceDate) =>
        referenceDate.Year - birthYear;

    /// Prüft eine einzelne Regel gegen die Eingaben
    public static bool IsSatisfied(Rule rule, CheckInput input, DateOnly referenceDate) =>
        rule.Field switch
        {
            RuleField.Age => CompareNumber(CalculateAge(input.BirthYear, referenceDate), rule),
            RuleField.GrossSalary => CompareNumber(input.GrossSalary, rule),
            RuleField.CommuteKm => CompareNumber(input.CommuteKm, rule),
            RuleField.LivesWithParents => CompareBool(input.LivesWithParents, rule),
            RuleField.TrainingType => CompareText(input.TrainingType.ToString(), rule),
            RuleField.PreviousQualification => CompareBool(input.PreviousQualification, rule),
            RuleField.IsMarried => CompareBool(input.IsMarried, rule),
            RuleField.ChildrenInHousehold => CompareBool(input.ChildrenInHousehold, rule),
            _ => false
        };

    // Ungültige Regeln (z. B. Wert "abc" bei einer Zahl) gelten als NICHT erfüllt,
    // damit eine fehlerhafte Regel nicht den ganzen Check abstürzen lässt.

    private static bool CompareNumber(decimal actual, Rule rule)
    {
        // InvariantCulture: Dezimalpunkt, unabhängig von der Spracheinstellung des Servers
        if (!decimal.TryParse(rule.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var expected))
        {
            return false;
        }

        return rule.Operator switch
        {
            RuleOperator.Equal => actual == expected,
            RuleOperator.NotEqual => actual != expected,
            RuleOperator.LessThan => actual < expected,
            RuleOperator.LessThanOrEqual => actual <= expected,
            RuleOperator.GreaterThan => actual > expected,
            RuleOperator.GreaterThanOrEqual => actual >= expected,
            _ => false
        };
    }

    private static bool CompareBool(bool actual, Rule rule)
    {
        if (!bool.TryParse(rule.Value, out var expected))
        {
            return false;
        }

        return rule.Operator switch
        {
            RuleOperator.Equal => actual == expected,
            RuleOperator.NotEqual => actual != expected,
            _ => false // "kleiner als true" ergibt keinen Sinn
        };
    }

    private static bool CompareText(string actual, Rule rule)
    {
        // Groß-/Kleinschreibung wird ignoriert ("incompany" == "InCompany")
        var isEqual = string.Equals(actual, rule.Value.Trim(), StringComparison.OrdinalIgnoreCase);

        return rule.Operator switch
        {
            RuleOperator.Equal => isEqual,
            RuleOperator.NotEqual => !isEqual,
            _ => false
        };
    }
}