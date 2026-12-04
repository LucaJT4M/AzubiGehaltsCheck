using System.ComponentModel.DataAnnotations;
using System.Text.Json;

namespace AzubiGehaltsCheck.Api.Validation;

/// <summary>
/// Akzeptiert nur syntaktisch gültiges JSON mit Objekt oder Array als Wurzel.
/// Die gespeicherten Ergebnisse werden dadurch nicht blind als Freitext übernommen.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
public sealed class JsonPayloadAttribute : ValidationAttribute
{
    public JsonPayloadAttribute()
        : base("The field {0} must contain a valid JSON object or array.")
    {
    }

    protected override ValidationResult? IsValid(object? value, ValidationContext validationContext)
    {
        if (value is not string text || string.IsNullOrWhiteSpace(text))
        {
            return Error(validationContext, $"The field {validationContext.MemberName} is required.");
        }

        try
        {
            using var document = JsonDocument.Parse(text);

            if (document.RootElement.ValueKind is not (JsonValueKind.Object or JsonValueKind.Array))
            {
                return Error(
                    validationContext,
                    $"The field {validationContext.MemberName} must contain a JSON object or array.");
            }
        }
        catch (JsonException)
        {
            return Error(
                validationContext,
                $"The field {validationContext.MemberName} must contain valid JSON.");
        }

        return ValidationResult.Success;
    }

    private static ValidationResult Error(ValidationContext validationContext, string message) =>
        new(message, validationContext.MemberName is null ? null : [validationContext.MemberName]);
}
