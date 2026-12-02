using System.ComponentModel.DataAnnotations;
using AzubiGehaltsCheck.Domain.Check;

namespace AzubiGehaltsCheck.Api.DTOs
{
    public record UpdateProfileRequest(
    [Range(1900, 2100)] int BirthYear,
    TrainingType TrainingType,
    [Range(0, 100_000)] decimal GrossSalary,
    bool LivesWithParents,
    [Range(0, 1_000)] decimal CommuteKm,
    bool PreviousQualification,
    bool IsMarried,
    bool ChildrenInHousehold);
}