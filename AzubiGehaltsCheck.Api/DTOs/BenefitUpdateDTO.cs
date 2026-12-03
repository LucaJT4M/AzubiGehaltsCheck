namespace AzubiGehaltsCheck.Api.DTOs
{
    public class BenefitUpdateDTO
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
    }
}