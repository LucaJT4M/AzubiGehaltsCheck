using AzubiGehaltsCheck.Api.DTOs;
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
    /// <summary>
    /// Leert die Stammdaten: alle Leistungen und Regeln werden gelöscht. Danach kann
    /// der Seeder (<c>POST /api/admin/AdminSeed</c>) die Startdaten neu schreiben.
    /// Profile, Ergebnisse und Benutzer bleiben unangetastet.
    /// </summary>
    [ApiController]
    [Authorize(Roles = "Admin")]
    [Route("api/admin/[controller]")]
    public class AdminWipeController(
        ApplicationDbContext dbContext,
        UserManager<ApplicationUser> userManager,
        IAuditLogger auditLogger) : ControllerBase
    {
        private readonly ApplicationDbContext _dbContext = dbContext;
        private readonly UserManager<ApplicationUser> _userManager = userManager;
        private readonly IAuditLogger _auditLogger = auditLogger;

        /// <summary>
        /// Löscht alle Regeln und Leistungen und liefert die Anzahl der gelöschten
        /// Datensätze zurück. Regeln werden zuerst entfernt, damit keine
        /// Fremdschlüsselverletzung entsteht.
        /// </summary>
        [HttpDelete]
        public async Task<IActionResult> Wipe(CancellationToken ct)
        {
            var userId = _userManager.GetUserId(User);
            if (userId == null)
            {
                return Unauthorized();
            }

            var ruleCount = await _dbContext.Rules.ExecuteDeleteAsync(ct);
            var benefitCount = await _dbContext.Benefits.ExecuteDeleteAsync(ct);

            await _auditLogger.LogAsync(userId, AuditAction.AdminDelete, success: true, ct);

            return Ok(new WipeResult(benefitCount, ruleCount));
        }
    }
}
