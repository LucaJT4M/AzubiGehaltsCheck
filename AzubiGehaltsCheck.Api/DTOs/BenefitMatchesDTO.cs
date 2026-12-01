// AzubiGehaltsCheck.Api/DTOs/Check/BenefitMatchDto.cs
namespace AzubiGehaltsCheck.Api.DTOs;

/// <summary>Eine Leistung, deren Regeln alle erfüllt sind – bewusst nicht die Entity.</summary>
public record BenefitMatchDto(
    int Id,
    string Name,
    string Description,
    string ApplicationUrl,
    string Source,
    DateOnly ValidFrom,
    DateOnly? ValidUntil);