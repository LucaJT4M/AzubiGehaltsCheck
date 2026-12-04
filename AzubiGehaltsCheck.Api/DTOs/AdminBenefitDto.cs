using AzubiGehaltsCheck.Domain.Entities;

namespace AzubiGehaltsCheck.Api.DTOs;

/// <summary>Leistung für die Admin-Seite: mit Status und allen Regeln.</summary>
public record AdminBenefitDto(
    int Id,
    string Name,
    string Description,
    string ApplicationUrl,
    string Source,
    DateOnly ValidFrom,
    DateOnly? ValidUntil,
    bool IsActive,
    List<AdminRuleDto> Rules);

/// <summary>Eine Regel einer Leistung, z. B. "Age LessThan 25".</summary>
public record AdminRuleDto(int Id, RuleField Field, RuleOperator Operator, string Value);
