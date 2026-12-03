using AzubiGehaltsCheck.Domain.Entities;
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
    public class AccountController(ApplicationDbContext dbContext, UserManager<ApplicationUser> userManager) : ControllerBase
    {
        private readonly ApplicationDbContext _dbContext = dbContext;
        private readonly UserManager<ApplicationUser> _userManager = userManager;

        /// <summary>
        /// Endpunkt, welcher der User selbst triggern kann um seinen Account mit allen Daten zu löschen. Anschließend wird ein Audit erstellt.
        /// </summary>
        /// <param name="ct"></param>
        /// <returns></returns>
        [HttpDelete]
        public async Task<IActionResult> DeleteOwnAccount(CancellationToken ct)
        {
            // checken ob User autorisiert ist
            var userId = _userManager.GetUserId(User);
            if (userId == null)
            {
                return Unauthorized();
            }

            // Profil daten löschen
            var profile = await _dbContext.Profiles
                .AsNoTracking()
                .Where(p => p.UserId == userId)
                .FirstOrDefaultAsync(ct);

            if (profile == null)
            {
                return NotFound("No profile Data found");
            }
            _ = _dbContext.Profiles.Remove(profile);

            // User in User Tabelle löschen
            var user = await _userManager.FindByIdAsync(userId);
            if (user == null) {
                return NotFound("User not found");
            }

            var userDeleteResult = await _userManager.DeleteAsync(user);
            if (!userDeleteResult.Succeeded)
            {
                return BadRequest(userDeleteResult.Errors);
            }

            // Audit Log hinzufügen
            var newAudit = new AuditLog() {
                UserId = userId.ToString(),
                Action = AuditAction.Delete,
                Time = DateTime.Now,
                Successfull = true
            };
            _ = await _dbContext.AuditLogs.AddAsync(newAudit, ct);

            return Ok();
        }
    }
}