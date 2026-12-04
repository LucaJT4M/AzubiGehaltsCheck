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
    /// Führt die Startdaten (Leistungen + Regeln) manuell aus. Gedacht für eine
    /// zurückgesetzte oder leere Datenbank, damit kein Neustart nötig ist.
    /// Vorhandene Daten werden nie überschrieben (siehe <see cref="DbSeeder"/>).
    /// </summary>
    [ApiController]
    [Authorize(Roles = "Admin")]
    [Route("api/admin/[controller]")]
    public class AdminSeedController(
        ApplicationDbContext dbContext,
        UserManager<ApplicationUser> userManager,
        IAuditLogger auditLogger) : ControllerBase
    {
        private readonly ApplicationDbContext _dbContext = dbContext;
        private readonly UserManager<ApplicationUser> _userManager = userManager;
        private readonly IAuditLogger _auditLogger = auditLogger;

        /// <summary>
        /// Schreibt die Startdaten, wenn die Datenbank noch leer ist.
        /// 200 mit <c>seeded=true</c> (geschrieben) oder <c>seeded=false</c> (schon vorhanden).
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> Seed(CancellationToken ct)
        {
            var userId = _userManager.GetUserId(User);
            if (userId == null)
            {
                return Unauthorized();
            }

            var seeded = await DbSeeder.SeedAsync(_dbContext, ct);
            var benefitCount = await _dbContext.Benefits.CountAsync(ct);

            await _auditLogger.LogAsync(userId, AuditAction.AdminCreate, success: true, ct);

            return Ok(new SeedResult(seeded, benefitCount));
        }
    }
}
