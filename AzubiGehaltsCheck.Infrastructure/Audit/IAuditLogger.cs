using AzubiGehaltsCheck.Domain.Entities;

namespace AzubiGehaltsCheck.Infrastructure.Audit;

/// <summary>
/// Schreibt Audit-Einträge für Logins, Fehlversuche und Admin-Änderungen
/// (Projektplan 5.3, Priorität 2). Es werden niemals Passwörter oder Profildaten übergeben.
/// </summary>
public interface IAuditLogger
{
    Task LogAsync(string userId, AuditAction action, bool success, CancellationToken ct = default);
}
