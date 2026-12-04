using Microsoft.AspNetCore.Identity;

namespace AzubiGehaltsCheck.Infrastructure.Identity;

/// <summary>
/// Projektplan 5.2: Passwörter werden gegen eine Liste bekannter unsicherer
/// Passwörter geprüft. Die Liste ist bewusst klein gehalten (die häufigsten
/// Passwörter im deutschsprachigen und englischsprachigen Raum).
/// </summary>
public sealed class CommonPasswordValidator : IPasswordValidator<ApplicationUser>
{
    private static readonly HashSet<string> CommonPasswords = new(StringComparer.OrdinalIgnoreCase)
    {
        "1234567890",
        "12345678910",
        "123456789",
        "12345678",
        "1234567890!",
        "passwort",
        "passwort1",
        "passwort123",
        "passwort1234",
        "passwort123!",
        "password",
        "password1",
        "password12",
        "password123",
        "password123!",
        "qwertz1234",
        "qwertz12345",
        "qwerty123",
        "qwerty1234",
        "qwerty12345",
        "qwertzuiop",
        "abcd123456",
        "abcdef1234",
        "iloveyou",
        "willkommen",
        "willkommen1",
        "sommer2024",
        "sommer2025",
        "winter2024",
        "winter2025",
        "azubi12345",
        "azubi123456",
        "administrator",
    };

    public Task<IdentityResult> ValidateAsync(
        UserManager<ApplicationUser> manager,
        ApplicationUser user,
        string? password)
    {
        if (!string.IsNullOrEmpty(password) && CommonPasswords.Contains(password))
        {
            return Task.FromResult(IdentityResult.Failed(new IdentityError
            {
                Code = "CommonPassword",
                Description = "Das Passwort ist zu häufig verwendet. Bitte ein anderes Passwort wählen.",
            }));
        }

        return Task.FromResult(IdentityResult.Success);
    }
}
