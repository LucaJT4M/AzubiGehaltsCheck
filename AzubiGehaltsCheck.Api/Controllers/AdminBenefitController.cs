using AutoMapper;
using AzubiGehaltsCheck.Api.DTOs;
using AzubiGehaltsCheck.Domain.Entities;
using AzubiGehaltsCheck.Infrastructure.Audit;
using AzubiGehaltsCheck.Infrastructure.Data;
using AzubiGehaltsCheck.Infrastructure.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace AzubiGehaltsCheck.Api.Controllers
{
    [ApiController]
    [Authorize(Roles = "Admin")]
    [Route("api/admin/[controller]")]
    public class AdminBenefitController(ApplicationDbContext dbContext, UserManager<ApplicationUser> userManager, IMapper mapper, IAuditLogger auditLogger) : ControllerBase
    {
        private readonly ApplicationDbContext _dbContext = dbContext;
        private readonly UserManager<ApplicationUser> _userManager = userManager;
        private readonly IMapper _mapper = mapper;
        private readonly IAuditLogger _auditLogger = auditLogger;

        /// Alle Leistungen (auch inaktive) mit ihren Regeln – für die Admin-Seite.
        [HttpGet]
        public async Task<ActionResult<List<AdminBenefitDto>>> GetAllBenefits(CancellationToken ct)
        {
            var userId = _userManager.GetUserId(User);
            if (userId == null)
            {
                return Unauthorized();
            }

            var benefits = await _dbContext.Benefits
                .AsNoTracking()
                .OrderBy(b => b.Name)
                .Select(b => new AdminBenefitDto(
                    b.Id,
                    b.Name,
                    b.Description,
                    b.ApplicationUrl,
                    b.Source,
                    b.ValidFrom,
                    b.ValidUntil,
                    b.IsActive,
                    b.Rules
                        .OrderBy(r => r.Id)
                        .Select(r => new AdminRuleDto(r.Id, r.Field, r.Operator, r.Value))
                        .ToList()))
                .ToListAsync(ct);

            return Ok(benefits);
        }

        [HttpPost]
        public async Task<IActionResult> CreateBenefit(BenefitPostDTO benefit, CancellationToken ct)
        {
            var userId = _userManager.GetUserId(User);
            if (userId == null)
            {
                return Unauthorized();
            }

            Benefit newBenefit = _mapper.Map<Benefit>(benefit);
            // Neue Leistungen gelten ab dem Tag, an dem sie angelegt werden
            newBenefit.ValidFrom = DateOnly.FromDateTime(DateTime.UtcNow);
            
            _dbContext.Benefits.Add(newBenefit);
            await _dbContext.SaveChangesAsync(ct);

            await _auditLogger.LogAsync(userId, AuditAction.AdminCreate, success: true, ct);

            return NoContent();
        }

        [HttpPut("{id}")]
        public async Task<ActionResult> UpdateBenefit(int id, BenefitUpdateDTO benefitUpdateDTO, CancellationToken ct)
        {
            var userId = _userManager.GetUserId(User);
            if (userId == null)
            {
                return Unauthorized();
            }

            // tracked on purpose: the mapper writes into this instance and
            // SaveChangesAsync has to see a modified entity.
            var benefit = await _dbContext.Benefits.FirstOrDefaultAsync(b => b.Id == id, ct);

            if (benefit is null)
            {
                return NotFound();
            }

            _mapper.Map(benefitUpdateDTO, benefit);

            await _dbContext.SaveChangesAsync(ct);

            await _auditLogger.LogAsync(userId, AuditAction.AdminUpdate, success: true, ct);

            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<ActionResult> DeleteBenefit(int id, CancellationToken ct)
        {
            var userId = _userManager.GetUserId(User);
            if (userId == null)
            {
                return Unauthorized();
            }

            var benefit = await _dbContext.Benefits.FirstOrDefaultAsync(b => b.Id == id, ct);

            if (benefit is null)
            {
                return NotFound();
            }

            _dbContext.Benefits.Remove(benefit);
            await _dbContext.SaveChangesAsync(ct);

            await _auditLogger.LogAsync(userId, AuditAction.AdminDelete, success: true, ct);

            return NoContent();
        }
    }
}