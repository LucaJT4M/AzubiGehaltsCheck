using AzubiGehaltsCheck.Domain.Entities;
using AzubiGehaltsCheck.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AzubiGehaltsCheck.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class BenefitController(ApplicationDbContext dbContext) : ControllerBase
    {
        private readonly ApplicationDbContext _dbContext = dbContext;

        [HttpGet]
        public async Task<ActionResult<IEnumerable<Benefit>>> GetBenefits()
        { // returnt nur aktive Leistungen (siehe Projektdoku)
            return await _dbContext.Benefits.Where(e => e.IsActive).ToListAsync();
        }
    }
}