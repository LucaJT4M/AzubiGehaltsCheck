using System.Security.Claims;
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
    [Route("api/[controller]")]
    [Authorize]
    public class AccountController(ApplicationDbContext dbContext, UserManager<ApplicationUser> userManager) : ControllerBase
    {
        private readonly ApplicationDbContext _dbContext = dbContext;
        private readonly UserManager<ApplicationUser> _userManager = userManager;

        [HttpGet]
        public async Task<IActionResult> GetAccountDetails(CancellationToken ct)
        {
            var userId = _userManager.GetUserId(User);
            if (userId is null) return Unauthorized();

            var profile = await _dbContext.Profiles
                .AsNoTracking()
                .SingleOrDefaultAsync(p => p.UserId == userId, ct);

            if (profile is null) return NotFound();   // or Ok(null) if the frontend prefers that

            return Ok(new UpdateProfileRequest(
                profile.YearBorn, profile.TrainingType, profile.GrossSalary,
                profile.LivesWithParents, profile.CommuteKm,
                profile.PreviousQualification, profile.IsMarried, profile.ChildrenInHousehold));
        }

        [HttpPut]
        public async Task<IActionResult> UpdateProfile(UpdateProfileRequest updateRequest, CancellationToken ct)
        {
            var userId = _userManager.GetUserId(User);
            if (userId is null) return Unauthorized();

            var profile = await _dbContext.Profiles
                .SingleOrDefaultAsync(p => p.UserId == userId, ct);

            if (profile is null)
            {
                profile = new Profile { UserId = userId };
                _dbContext.Profiles.Add(profile);
            }

            profile.YearBorn = updateRequest.YearBorn;
            profile.TrainingType = updateRequest.TrainingType;
            profile.GrossSalary = updateRequest.GrossSalary;
            profile.LivesWithParents = updateRequest.LivesWithParents;
            profile.CommuteKm = updateRequest.CommuteKm;
            profile.PreviousQualification = updateRequest.PreviousQualification;
            profile.IsMarried = updateRequest.IsMarried;
            profile.ChildrenInHousehold = updateRequest.ChildrenInHousehold;

            await _dbContext.SaveChangesAsync(ct);

            return NoContent();
        }
    }
}