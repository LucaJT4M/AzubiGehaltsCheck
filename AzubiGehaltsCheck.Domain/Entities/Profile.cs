using AzubiGehaltsCheck.Domain.Check;

namespace AzubiGehaltsCheck.Domain.Entities
{
    /// Freiwillig gespeicherte Angaben eines Nutzers zum Vorausfüllen des Fragebogens.
    /// Alle Felder sind optional (Datenminimierung nach DSGVO).
    public class Profile
    {
        public int Id { get; set; }
        public required string UserId { get; set; }
        public int? YearBorn { get; set; }
        public TrainingType? TrainingType { get; set; }
        public decimal? GrossSalary { get; set; }
        public bool? LivesWithParents { get; set; }
        public decimal? CommuteKm { get; set; }
        public bool? PreviousQualification { get; set; }
        public bool? IsMarried { get; set; }
        public bool? ChildrenInHousehold { get; set; }
    }
}