using AzubiGehaltsCheck.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc;

namespace AzubiGehaltsCheck.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class CheckController(ApplicationDbContext dbContext) : ControllerBase
    {
        private readonly ApplicationDbContext _dbContext = dbContext;

        [HttpPost]
        public async Task<ActionResult<string>> CheckForBenefitWithoutSaving()
        {
            return "checkt";
        }
    }
}