namespace AzubiGehaltsCheck.Domain.Entities;

/// Eine Leistung, auf die Azubis Anspruch haben können (z. B. BAB).
public class Benefit
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    /// Link zum Antrag.
    public string ApplicationUrl { get; set; } = string.Empty;
    /// Rechtsquelle bzw. offizielle Seite, aus der die Regeln stammen
    public string Source { get; set; } = string.Empty;
    public DateOnly ValidFrom { get; set; }
    public DateOnly? ValidUntil { get; set; }
    public bool IsActive { get; set; } = true;
    public List<Rule> Rules { get; set; } = [];
}