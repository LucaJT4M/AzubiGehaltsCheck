using System.Data;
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

namespace AzubiGehaltsCheck.Api.Controllers
{
    [ApiController]
    [Authorize(Roles = "Admin")]
    [Route("api/admin/[controller]")]
    public class AdminRulesController(ApplicationDbContext dbContext, UserManager<ApplicationUser> userManager, IMapper mapper, IAuditLogger auditLogger) : ControllerBase
    {
        private readonly ApplicationDbContext _dbContext = dbContext;
        private readonly UserManager<ApplicationUser> _userManager = userManager;
        private readonly IMapper _mapper = mapper;
        private readonly IAuditLogger _auditLogger = auditLogger;
        
        [HttpPost("{benefitid}")]
        public async Task<IActionResult> AddRule(int benefitid, RulePostDTO rulePostDTO, CancellationToken ct)
        {
            var userId = _userManager.GetUserId(User);
            if (userId == null)
            {
                return Unauthorized();
            }

            var newRule = new Domain.Entities.Rule();
            _mapper.Map(rulePostDTO, newRule);
            newRule.BenefitId = benefitid;

            _dbContext.Rules.Add(newRule);
            await _dbContext.SaveChangesAsync(ct);

            await _auditLogger.LogAsync(userId, AuditAction.AdminCreate, success: true, ct);

            return NoContent();
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateRule(int id, RuleUpdateDTO updateDTO, CancellationToken ct)
        {
            var userId = _userManager.GetUserId(User);
            if (userId == null)
            {
                return Unauthorized();
            }

            var rule = await _dbContext.Rules.FirstOrDefaultAsync(r => r.Id == id, ct);

            if (rule is null)
            {
                return NotFound();
            }

            _mapper.Map(updateDTO, rule);

            await _dbContext.SaveChangesAsync(ct);

            await _auditLogger.LogAsync(userId, AuditAction.AdminUpdate, success: true, ct);

            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteRule(int id, CancellationToken ct)
        {
            var userId = _userManager.GetUserId(User);
            if (userId == null)
            {
                return Unauthorized();
            }

            var rule = await _dbContext.Rules.FirstOrDefaultAsync(r => r.Id == id, ct);
            if (rule == null) {
                return NotFound("Rule wasn't found");
            }

            _dbContext.Rules.Remove(rule);
            await _dbContext.SaveChangesAsync(ct);

            await _auditLogger.LogAsync(userId, AuditAction.AdminDelete, success: true, ct);

            return NoContent();
        }
    }
}