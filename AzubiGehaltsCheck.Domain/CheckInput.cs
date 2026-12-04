using System.ComponentModel.DataAnnotations;

namespace AzubiGehaltsCheck.Domain.Check;

/// <summary>Art der Ausbildung.</summary>
public enum TrainingType
{
    /// <summary>Betriebliche bzw. duale Ausbildung.</summary>
    InCompany,
    /// <summary>Schulische Ausbildung.</summary>
    SchoolBased
}

/// <summary>Antworten aus dem Fragebogen.</summary>
/// <remarks>
/// "property:" ist bei Records nötig: ohne Target landen die Attribute nur am
/// Konstruktorparameter und die MVC-Validierung würde sie nicht prüfen.
/// </remarks>
public record CheckInput(
    [property: Range(1900, 2100)] int BirthYear,
    [property: EnumDataType(typeof(TrainingType))] TrainingType TrainingType,
    [property: Range(0, 100_000)] decimal GrossSalary,
    bool LivesWithParents,
    [property: Range(0, 1_000)] decimal CommuteKm,
    bool PreviousQualification,
    bool IsMarried,
    bool ChildrenInHousehold);