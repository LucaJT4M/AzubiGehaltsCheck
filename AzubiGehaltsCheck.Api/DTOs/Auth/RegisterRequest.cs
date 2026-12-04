using System.ComponentModel.DataAnnotations;

namespace AzubiGehaltsCheck.Api.DTOs.Auth;

public class RegisterRequest
{
    [Required, EmailAddress, StringLength(254)]
    public required string Email { get; init; }

    [Required, StringLength(128, MinimumLength = 10)]
    public required string Password { get; init; }
}
