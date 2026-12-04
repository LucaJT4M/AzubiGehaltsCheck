namespace AzubiGehaltsCheck.Domain.Check;

/// <summary>Art der Ausbildung.</summary>
public enum TrainingType
{
    /// <summary>Betriebliche bzw. duale Ausbildung.</summary>
    InCompany,
    /// <summary>Schulische Ausbildung.</summary>
    SchoolBased
}

/// <summary>Antworten aus dem Fragebogen (reine Domänen-Eingabe, ohne HTTP-Validierung).</summary>
public record CheckInput(
    int BirthYear,
    TrainingType TrainingType,
    decimal GrossSalary,
    bool LivesWithParents,
    decimal CommuteKm,
    bool PreviousQualification,
    bool IsMarried,
    bool ChildrenInHousehold);
