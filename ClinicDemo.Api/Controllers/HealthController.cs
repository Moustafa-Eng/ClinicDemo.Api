using ClinicDemo.Data.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ClinicDemo.Api.Controllers
{
    [ApiController]
    [Route("api/health")]
    [AllowAnonymous]
    public class HealthController : ControllerBase
    {
        private readonly ClinicContext _db;

        public HealthController(ClinicContext db) => _db = db;

        [HttpGet]
        public async Task<IActionResult> Get()
        {
            var canConnect = await _db.Database.CanConnectAsync();

            var payload = new
            {
                status = canConnect ? "ok" : "degraded",
                database = canConnect ? "up" : "down",
                serverTimeUtc = DateTime.UtcNow
            };

            if (!canConnect)
                return StatusCode(StatusCodes.Status503ServiceUnavailable, payload);

            return Ok(payload);
        }
    }
}
