using System.ComponentModel.DataAnnotations;

namespace AzubiGehaltsCheck.Api.Validation;

/// <summary>
/// Akzeptiert nur absolute http(s)-URLs. Verhindert, dass z. B. javascript:- oder
/// data:-Links als Antrags- oder Quellenlink gespeichert und im Frontend ausgegeben werden.
/// </summary>
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
public sealed class HttpUrlAttribute : ValidationAttribute
{
    public HttpUrlAttribute()
        : base("The field {0} must be an absolute http(s) URL.")
    {
    }

    public override bool IsValid(object? value)
    {
        if (value is not string text || string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        return Uri.TryCreate(text.Trim(), UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
            && !string.IsNullOrWhiteSpace(uri.Host);
    }
}
