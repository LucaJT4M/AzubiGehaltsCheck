using AutoMapper;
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
    [Authorize(Roles = "Admin")]
    [Route("api/admin/[controller]")]
    public class AdminBenefitController(ApplicationDbContext dbContext, UserManager<ApplicationUser> userManager, IMapper mapper) : ControllerBase
    {
        private readonly ApplicationDbContext _dbContext = dbContext;
        private readonly UserManager<ApplicationUser> _userManager = userManager;
        private readonly IMapper _mapper = mapper;

        [HttpPost]
        public async Task<IActionResult> CreateBenefit(BenefitPostDTO benefit, CancellationToken ct)
        {
            var userId = _userManager.GetUserId(User);
            if (userId == null)
            {
                return Unauthorized();
            }

            var newBenefit = new Benefit();
            _mapper.Map(benefit, newBenefit);
            
            _ = await _dbContext.Benefits.AddAsync(newBenefit, ct);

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

            var benefit = await _dbContext.Benefits.AsNoTracking().FirstOrDefaultAsync(b => b.Id == id, ct);

            if (benefit is null)
            {
                return NotFound();
            }

            _mapper.Map(benefitUpdateDTO, benefit);

            await _dbContext.SaveChangesAsync(ct);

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

            var benefit = await _dbContext.Benefits.AsNoTracking().FirstOrDefaultAsync(b => b.Id == id, ct);

            if (benefit is null)
            {
                return NotFound();
            }

            _ = _dbContext.Benefits.Remove(benefit);
            
            return NoContent();
        }
    }
}