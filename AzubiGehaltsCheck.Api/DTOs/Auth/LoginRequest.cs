using System.ComponentModel.DataAnnotations;

namespace AzubiGehaltsCheck.Api.DTOs.Auth;

public class LoginRequest
{
    [Required, EmailAddress, StringLength(254)]
    public required string Email { get; init; }

    // Obergrenze gegen überlange Eingaben; die eigentliche Prüfung übernimmt Identity.
    [Required, StringLength(128, MinimumLength = 1)]
    public required string Password { get; init; }
}
