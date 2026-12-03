using System.ComponentModel.DataAnnotations;
using AzubiGehaltsCheck.Domain.Entities;

namespace AzubiGehaltsCheck.Api.DTOs
{
    public class RulePostDTO
    {
        [EnumDataType(typeof(RuleField))]
        public RuleField Field { get; init; }

        [EnumDataType(typeof(RuleOperator))]
        public RuleOperator Operator { get; init; }

        [Required]
        public string Value { get; init; } = string.Empty;
    }
}