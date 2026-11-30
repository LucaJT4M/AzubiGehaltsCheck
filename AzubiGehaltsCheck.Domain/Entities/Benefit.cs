namespace AzubiGehaltsCheck.Domain.Entities;

/// Eine Leistung, auf die Azubis Anspruch haben können (z. B. BAB).
public class Benefit
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public required string Description { get; set; }
    /// Link zum Antrag.
    public required string ApplicationUrl { get; set; }
    /// Rechtsquelle bzw. offizielle Seite, aus der die Regeln stammen
    public required string Source { get; set; }
    public DateOnly ValidFrom { get; set; }
    public DateOnly? ValidUntil { get; set; }
    public bool IsActive { get; set; } = true;

    public List<Rule> Rules { get; set; } = [];
}