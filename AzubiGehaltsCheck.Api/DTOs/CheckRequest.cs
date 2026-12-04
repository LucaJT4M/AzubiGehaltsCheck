using System.ComponentModel.DataAnnotations;
using AzubiGehaltsCheck.Domain.Check;

namespace AzubiGehaltsCheck.Api.DTOs;

/// <summary>
/// Request des Anspruchs-Checks. Bewusst eine Klasse mit Properties: MVC und Swagger
/// lesen die Validierungsmetadaten dort. Die Domäne bleibt frei von HTTP-Validierung,
/// das Mapping erfolgt über <see cref="ToCheckInput"/>.
/// </summary>
public class CheckRequest
{
    [Range(1900, 2100)]
    public int BirthYear { get; init; }

    [EnumDataType(typeof(TrainingType))]
    public TrainingType TrainingType { get; init; }

    [Range(0, 100_000)]
    public decimal GrossSalary { get; init; }

    public bool LivesWithParents { get; init; }

    [Range(0, 1_000)]
    public decimal CommuteKm { get; init; }

    public bool PreviousQualification { get; init; }

    public bool IsMarried { get; init; }

    public bool ChildrenInHousehold { get; init; }

    public CheckInput ToCheckInput() => new(
        BirthYear,
        TrainingType,
        GrossSalary,
        LivesWithParents,
        CommuteKm,
        PreviousQualification,
        IsMarried,
        ChildrenInHousehold);
}
