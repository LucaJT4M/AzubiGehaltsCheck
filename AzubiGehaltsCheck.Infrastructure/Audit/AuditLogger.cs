using AzubiGehaltsCheck.Domain.Entities;
using AzubiGehaltsCheck.Infrastructure.Data;

namespace AzubiGehaltsCheck.Infrastructure.Audit;

public sealed class AuditLogger(ApplicationDbContext dbContext) : IAuditLogger
{
    private readonly ApplicationDbContext _dbContext = dbContext;

    public async Task LogAsync(string userId, AuditAction action, bool success, CancellationToken ct = default)
    {
        // Ohne Benutzerkennung lässt sich kein Eintrag zuordnen (z. B. Login mit
        // unbekannter E-Mail); solche Versuche deckt die Anwendungsprotokollierung ab.
        if (string.IsNullOrWhiteSpace(userId))
        {
            return;
        }

        _dbContext.AuditLogs.Add(new AuditLog
        {
            UserId = userId,
            Action = action,
            Time = DateTime.UtcNow,
            Successfull = success
        });

        await _dbContext.SaveChangesAsync(ct);
    }
}
