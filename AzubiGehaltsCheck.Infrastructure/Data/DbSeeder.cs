using AzubiGehaltsCheck.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AzubiGehaltsCheck.Infrastructure.Data;

/// <summary>
/// Füllt eine leere Datenbank mit den Startdaten: Leistungen und ihre Regeln.
/// Läuft nur, wenn noch KEINE Leistung existiert. Spätere Änderungen über die
/// Admin-Endpunkte werden dadurch nie überschrieben.
/// </summary>
/// <remarks>
/// Alle Regeln einer Leistung sind UND-verknüpft (siehe RuleEvaluator).
/// Bedingungen mit ODER (z. B. BAB: "über 18 ODER verheiratet ODER Kind")
/// lassen sich damit nicht abbilden. Sie stehen deshalb in der Beschreibung,
/// und das Ergebnis ist ein Hinweis "Anspruch möglich", keine Zusage.
/// Stand der Beträge und Grenzen: 2026.
/// </remarks>
public static class DbSeeder
{
    /// <summary>Schreibt die Startdaten, wenn noch keine Leistung existiert.</summary>
    /// <returns>true, wenn die Daten geschrieben wurden; false, wenn bereits Daten vorhanden waren.</returns>
    public static async Task<bool> SeedAsync(ApplicationDbContext db, CancellationToken ct = default)
    {
        if (await db.Benefits.AnyAsync(ct))
        {
            return false;
        }

        db.Benefits.AddRange(CreateBenefits());
        await db.SaveChangesAsync(ct);
        return true;
    }

    /// Öffentlich, damit Tests die Startdaten ohne Datenbank prüfen können.
    public static List<Benefit> CreateBenefits() =>
    [
        new()
        {
            Name = "Berufsausbildungsbeihilfe (BAB)",
            Description =
                "Monatlicher Zuschuss der Agentur für Arbeit, den du nicht zurückzahlen musst. " +
                "Für eine betriebliche Erstausbildung, wenn du nicht bei deinen Eltern wohnst, weil der " +
                "Betrieb zu weit weg ist – oder wenn du mindestens 18 bist, verheiratet bist oder ein Kind hast. " +
                "Die Höhe hängt von deiner Vergütung, deiner Miete und dem Einkommen deiner Eltern ab.",
            ApplicationUrl = "https://www.arbeitsagentur.de/bildung/ausbildung/berufsausbildungsbeihilfe-bab",
            Source = "https://www.gesetze-im-internet.de/sgb_3/__56.html",
            ValidFrom = new DateOnly(2026, 1, 1),
            Rules =
            [
                Rule(RuleField.TrainingType, RuleOperator.Equal, "InCompany"),
                Rule(RuleField.LivesWithParents, RuleOperator.Equal, "false"),
                Rule(RuleField.PreviousQualification, RuleOperator.Equal, "false")
            ]
        },
        new()
        {
            Name = "Schüler-BAföG",
            Description =
                "Zuschuss für eine schulische Berufsausbildung (z. B. an einer Berufsfachschule), " +
                "den du nicht zurückzahlen musst. Bei einer Ausbildung mit Berufsabschluss auch dann, " +
                "wenn du bei deinen Eltern wohnst. Die Höhe hängt vom Einkommen deiner Eltern ab.",
            ApplicationUrl = "https://www.xn--bafg-7qa.de/bafoeg/de/antrag-stellen/alle-antragsformulare/alle-antragsformulare_node.html",
            Source = "https://www.gesetze-im-internet.de/baf_g/__2.html",
            ValidFrom = new DateOnly(2026, 1, 1),
            Rules =
            [
                Rule(RuleField.TrainingType, RuleOperator.Equal, "SchoolBased"),
                Rule(RuleField.PreviousQualification, RuleOperator.Equal, "false"),
                Rule(RuleField.Age, RuleOperator.LessThan, "45")
            ]
        },
        new()
        {
            Name = "Kindergeld",
            Description =
                "Deine Eltern bekommen für dich Kindergeld, solange du in Ausbildung und unter 25 bist " +
                "(2026: 259 € pro Monat). Deine Ausbildungsvergütung spielt dabei keine Rolle. " +
                "Ab 18 müssen deine Eltern der Familienkasse die Ausbildung nachweisen.",
            ApplicationUrl = "https://www.arbeitsagentur.de/familie-und-kinder",
            Source = "https://www.gesetze-im-internet.de/estg/__32.html",
            ValidFrom = new DateOnly(2026, 1, 1),
            Rules =
            [
                Rule(RuleField.Age, RuleOperator.LessThan, "25")
            ]
        },
        new()
        {
            Name = "Kindergeld für dein eigenes Kind",
            Description =
                "Lebt ein eigenes Kind in deinem Haushalt, kannst du selbst Kindergeld für dieses Kind " +
                "beantragen (2026: 259 € pro Monat und Kind).",
            ApplicationUrl = "https://www.arbeitsagentur.de/familie-und-kinder",
            Source = "https://www.gesetze-im-internet.de/estg/__66.html",
            ValidFrom = new DateOnly(2026, 1, 1),
            Rules =
            [
                Rule(RuleField.ChildrenInHousehold, RuleOperator.Equal, "true")
            ]
        },
        new()
        {
            Name = "Fahrtkosten in der Steuererklärung",
            Description =
                "Für den Weg zum Betrieb kannst du 38 Cent pro Kilometer der einfachen Strecke und " +
                "Arbeitstag als Werbungskosten angeben – egal ob mit Auto, Bahn oder Fahrrad. " +
                "Wurde dir Lohnsteuer abgezogen, bekommst du so oft Geld zurück.",
            ApplicationUrl = "https://www.elster.de",
            Source = "https://www.gesetze-im-internet.de/estg/__9.html",
            ValidFrom = new DateOnly(2026, 1, 1),
            Rules =
            [
                Rule(RuleField.CommuteKm, RuleOperator.GreaterThan, "0")
            ]
        },
        new()
        {
            Name = "Keine Sozialabgaben (Geringverdienergrenze)",
            Description =
                "Verdienst du in der betrieblichen Ausbildung höchstens 325 € brutto im Monat, zahlt dein " +
                "Betrieb die Beiträge zur Sozialversicherung allein. Dein Brutto ist dann dein Netto. " +
                "Ein Antrag ist nicht nötig – prüfe aber deine Gehaltsabrechnung.",
            ApplicationUrl = "https://www.deutsche-rentenversicherung.de/DRV/DE/Experten/Arbeitgeber-und-Steuerberater/summa-summarum/Lexikon/B/beitragstragung.html",
            Source = "https://www.gesetze-im-internet.de/sgb_4/__20.html",
            ValidFrom = new DateOnly(2003, 8, 1),
            Rules =
            [
                Rule(RuleField.TrainingType, RuleOperator.Equal, "InCompany"),
                Rule(RuleField.GrossSalary, RuleOperator.LessThanOrEqual, "325")
            ]
        }
    ];

    private static Rule Rule(RuleField field, RuleOperator op, string value) =>
        new() { Field = field, Operator = op, Value = value };
}
