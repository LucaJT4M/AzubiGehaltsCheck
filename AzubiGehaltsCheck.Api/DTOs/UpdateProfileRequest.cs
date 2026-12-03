using System.ComponentModel.DataAnnotations;
using AzubiGehaltsCheck.Domain.Check;

namespace AzubiGehaltsCheck.Api.DTOs
{
    /// Profil zum Lesen und Speichern; null = keine Angabe
    public record UpdateProfileRequest(
        [Range(1900, 2100)] int? YearBorn,
        TrainingType? TrainingType,
        [Range(0, 100_000)] decimal? GrossSalary,
        bool? LivesWithParents,
        [Range(0, 1_000)] decimal? CommuteKm,
        bool? PreviousQualification,
        bool? IsMarried,
        bool? ChildrenInHousehold)
    {
        /// true, wenn keine einzige Angabe gemacht wurde
        public bool IsEmpty =>
            YearBorn is null && TrainingType is null && GrossSalary is null &&
            LivesWithParents is null && CommuteKm is null &&
            PreviousQualification is null && IsMarried is null && ChildrenInHousehold is null;
    }
}