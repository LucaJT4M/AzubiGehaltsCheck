using System.ComponentModel.DataAnnotations;
using AzubiGehaltsCheck.Domain.Entities;

namespace AzubiGehaltsCheck.Api.DTOs
{
    public class RuleUpdateDTO
    {
        public int BenefitId { get; set; }
        [EnumDataType(typeof(RuleField))]
        public RuleField Field { get; init; }

        [EnumDataType(typeof(RuleOperator))]
        public RuleOperator Operator { get; init; }

        [Required]
        public string Value { get; init; } = string.Empty;
    }
}