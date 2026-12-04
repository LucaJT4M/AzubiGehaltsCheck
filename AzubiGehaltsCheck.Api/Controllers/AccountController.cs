using AzubiGehaltsCheck.Domain.Entities;
using AzubiGehaltsCheck.Infrastructure.Audit;
using AzubiGehaltsCheck.Infrastructure.Data;
using AzubiGehaltsCheck.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AzubiGehaltsCheck.Api.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/[controller]")]
    public class AccountController(
        ApplicationDbContext dbContext,
        UserManager<ApplicationUser> userManager,
        IAuditLogger auditLogger) : ControllerBase
    {
        private readonly ApplicationDbContext _dbContext = dbContext;
        private readonly UserManager<ApplicationUser> _userManager = userManager;
        private readonly IAuditLogger _auditLogger = auditLogger;

        /// <summary>
        /// Endpunkt, welcher der User selbst triggern kann um seinen Account mit allen Daten zu löschen. Anschließend wird ein Audit erstellt.
        /// </summary>
        [HttpDelete]
        public async Task<IActionResult> DeleteOwnAccount(CancellationToken ct)
        {
            // checken ob User autorisiert ist
            var userId = _userManager.GetUserId(User);
            if (userId == null)
            {
                return Unauthorized();
            }

            // User in User Tabelle suchen
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null)
            {
                return NotFound("User not found");
            }

            // Ein Konto muss auch ohne gespeichertes Profil löschbar sein
            // (Projektplan 2.1/5.3: Kontolöschung inklusive aller zugehörigen Daten).
            _ = await _dbContext.Profiles
                .Where(p => p.UserId == userId)
                .ExecuteDeleteAsync(ct);

            // Ergebnisse, Tokens und Rollen hängen per FK am Benutzer und werden mitgelöscht.
            var userDeleteResult = await _userManager.DeleteAsync(user);
            if (!userDeleteResult.Succeeded)
            {
                return BadRequest(userDeleteResult.Errors);
            }

            // Der Audit-Eintrag hat bewusst keinen FK und überlebt damit die Löschung.
            await _auditLogger.LogAsync(userId, AuditAction.Delete, success: true, ct);

            return Ok();
        }
    }
}
