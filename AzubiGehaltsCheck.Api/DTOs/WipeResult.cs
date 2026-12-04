namespace AzubiGehaltsCheck.Api.DTOs
{
    /// <summary>Anzahl der gelöschten Datensätze beim Leeren von Leistungen und Regeln.</summary>
    public record WipeResult(int BenefitCount, int RuleCount);
}
