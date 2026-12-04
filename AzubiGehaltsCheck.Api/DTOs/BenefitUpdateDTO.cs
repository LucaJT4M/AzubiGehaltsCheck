using System.ComponentModel.DataAnnotations;
using AzubiGehaltsCheck.Api.Validation;

namespace AzubiGehaltsCheck.Api.DTOs
{
    public class BenefitUpdateDTO : IValidatableObject
    {
        public int Id { get; set; }
        [Required, StringLength(200)]
        public required string Name { get; set; }
        [Required, StringLength(2000)]
        public required string Description { get; set; }
        /// Link zum Antrag.
        [Required, StringLength(500), HttpUrl]
        public required string ApplicationUrl { get; set; }
        /// Rechtsquelle bzw. offizielle Seite, aus der die Regeln stammen
        [Required, StringLength(500), HttpUrl]
        public required string Source { get; set; }
        public DateOnly ValidFrom { get; set; }
        public DateOnly? ValidUntil { get; set; }
        public bool IsActive { get; set; } = true;

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (ValidUntil is not null && ValidUntil < ValidFrom)
            {
                yield return new ValidationResult(
                    "ValidUntil must not be earlier than ValidFrom.",
                    [nameof(ValidUntil)]);
            }
        }
    }
}
