using System.ComponentModel.DataAnnotations;
using AzubiGehaltsCheck.Api.Validation;
using AzubiGehaltsCheck.Domain.Entities;

namespace AzubiGehaltsCheck.Api.DTOs
{
    public class RuleUpdateDTO : IValidatableObject
    {
        public int BenefitId { get; set; }
        [EnumDataType(typeof(RuleField))]
        public RuleField Field { get; init; }

        [EnumDataType(typeof(RuleOperator))]
        public RuleOperator Operator { get; init; }

        [Required]
        [StringLength(100)]
        public string Value { get; init; } = string.Empty;

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (!RuleValueValidator.IsValid(Field, Value))
            {
                yield return new ValidationResult(
                    $"Value '{Value}' is not valid for rule field '{Field}'.",
                    [nameof(Value)]);
            }

            if (!RuleValueValidator.IsOperatorAllowed(Field, Operator))
            {
                yield return new ValidationResult(
                    $"Operator '{Operator}' cannot be used with rule field '{Field}'.",
                    [nameof(Operator)]);
            }
        }
    }
}
