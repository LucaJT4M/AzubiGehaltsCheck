namespace AzubiGehaltsCheck.Api.DTOs
{
    /// <summary>
    /// Ergebnis des manuellen Seedings: <c>Seeded</c> ist false, wenn die Datenbank
    /// bereits Leistungen enthielt (der Seeder überschreibt nie vorhandene Daten).
    /// </summary>
    public record SeedResult(bool Seeded, int BenefitCount);
}
