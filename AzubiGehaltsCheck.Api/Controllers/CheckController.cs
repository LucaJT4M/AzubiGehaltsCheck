using AzubiGehaltsCheck.Api.DTOs;
using AzubiGehaltsCheck.Domain.Check;
using AzubiGehaltsCheck.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace AzubiGehaltsCheck.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class CheckController(ApplicationDbContext dbContext) : ControllerBase
    {
        private readonly ApplicationDbContext _dbContext = dbContext;

        [EnableRateLimiting("check")]
        [HttpPost]
        public async Task<ActionResult<IEnumerator<BenefitMatchDto>>> CheckForBenefitWithoutSaving(
            [FromBody] CheckRequest request, CancellationToken ct
        )
        {
            var benefits = await _dbContext.Benefits
                .Include(b => b.Rules)
                .Where(b => b.IsActive)
                .ToListAsync(ct);

            var matches = RuleEvaluator.FindMatchingBenefits(
                benefits, request.ToCheckInput(), DateOnly.FromDateTime(DateTime.UtcNow));

            return Ok(matches.Select(b => new BenefitMatchDto(b.Id, b.Name, b.Description, b.ApplicationUrl, b.Source, b.ValidFrom, b.ValidUntil)));
        }
    }
}