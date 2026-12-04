/// <summary>
/// Logeintragsklasse zum dokumentieren von Logins und Admin änderungen
/// </summary>

namespace AzubiGehaltsCheck.Domain.Entities
{
    public class AuditLog
    {
        public int Id { get; set; } // PK
        public required string UserId { get; set; } // FK von User
        public AuditAction Action { get; set; }
        public DateTime Time { get; set; }
        public bool Successfull { get; set; }
    }

    /// <summary>
    /// Enum für alle Audit Actions welche es gibt
    /// </summary>
    public enum AuditAction
    {
        Login = 0,
        Register = 1,
        Delete = 2,
        AdminCreate = 3,
        AdminUpdate = 4,
        AdminDelete = 5
    }
}