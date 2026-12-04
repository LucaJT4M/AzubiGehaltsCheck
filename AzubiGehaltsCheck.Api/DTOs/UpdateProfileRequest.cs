using System.ComponentModel.DataAnnotations;
using AzubiGehaltsCheck.Domain.Check;

namespace AzubiGehaltsCheck.Api.DTOs
{
    /// Profil zum Lesen und Speichern; null = keine Angabe
    public class UpdateProfileRequest
    {
        [Range(1900, 2100)]
        public int? YearBorn { get; init; }

        [EnumDataType(typeof(TrainingType))]
        public TrainingType? TrainingType { get; init; }

        [Range(0, 100_000)]
        public decimal? GrossSalary { get; init; }

        public bool? LivesWithParents { get; init; }

        [Range(0, 1_000)]
        public decimal? CommuteKm { get; init; }

        public bool? PreviousQualification { get; init; }

        public bool? IsMarried { get; init; }

        public bool? ChildrenInHousehold { get; init; }

        /// true, wenn keine einzige Angabe gemacht wurde
        public bool IsEmpty =>
            YearBorn is null && TrainingType is null && GrossSalary is null &&
            LivesWithParents is null && CommuteKm is null &&
            PreviousQualification is null && IsMarried is null && ChildrenInHousehold is null;
    }
}
