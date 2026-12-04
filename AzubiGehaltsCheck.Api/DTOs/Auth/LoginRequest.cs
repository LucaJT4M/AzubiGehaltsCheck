using System.ComponentModel.DataAnnotations;

namespace AzubiGehaltsCheck.Api.DTOs.Auth;

// "property:" ist bei Records nötig: ohne Target landen die Attribute nur am
// Konstruktorparameter und die MVC-Validierung würde sie nicht prüfen.
public record LoginRequest(
    [property: Required, EmailAddress, StringLength(254)] string Email,
    // Obergrenze gegen überlange Eingaben; die eigentliche Prüfung übernimmt Identity.
    [property: Required, StringLength(128, MinimumLength = 1)] string Password
);
