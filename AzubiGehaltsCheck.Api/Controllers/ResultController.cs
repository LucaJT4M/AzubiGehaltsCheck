using AzubiGehaltsCheck.Api.DTOs;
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
    public class ResultController(ApplicationDbContext dbContext, UserManager<ApplicationUser> userManager) : ControllerBase
    {
        private readonly ApplicationDbContext _dbContext = dbContext;
        private readonly UserManager<ApplicationUser> _userManger = userManager;
        [HttpGet]
        public async Task<ActionResult<IReadOnlyList<Result>>> GetOwnResults(CancellationToken ct)
        {   
            var userId = _userManger.GetUserId(User);
            if (userId == null)
            {
                return Unauthorized();
            }

            var results = await _dbContext.Results
                .AsNoTracking()
                .Where(result => result.UserId == userId)
                .OrderByDescending(result => result.CreatedAt)
                .ToListAsync(ct);

            return Ok(results);
        }

        [HttpPost]
        public async Task<IActionResult> SaveToResults(PostResult resultInputs, CancellationToken ct)
        {
            var userId = _userManger.GetUserId(User);
            if (userId == null)
            {
                return Unauthorized();
            }

            var newResult = new Result()
            {
                UserId = userId,
                Inputs = resultInputs.Inputs,
                SearchOutputs = resultInputs.SearchOutputs,
                CreatedAt = DateTime.Now
            };

            try
            {
                await _dbContext.Results.AddAsync(newResult);
                await _dbContext.SaveChangesAsync(ct);
                return Ok("Successfully created Result");
            }
            catch (System.Exception)
            {
                return BadRequest(new ProblemDetails
                {
                    Title = "Result could not be saved.",
                    Detail = "The result could not be stored.",
                    Status = StatusCodes.Status400BadRequest
                });
            }
        }
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteResultById(int id, CancellationToken ct)
        {
            var userId = _userManger.GetUserId(User);
            if (userId == null)
            {
                return Unauthorized();
            }

            var result = await _dbContext.Results
                .Where(r => r.Id == id && r.UserId == userId)
                .FirstOrDefaultAsync(ct);

            if (result is null)
            {
                return NotFound();
            }

            _dbContext.Remove(result);
            await _dbContext.SaveChangesAsync(ct);

            return Ok("Deleted Result successfully");
        }
    }
}