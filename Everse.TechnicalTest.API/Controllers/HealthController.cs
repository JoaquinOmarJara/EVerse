using Microsoft.AspNetCore.Mvc;

namespace TechnicalTest.Api.Controllers
{
    [ApiController]
    public class HealthController : ControllerBase
    {
        [HttpGet("/health")]
        [ProducesResponseType(typeof(string), 200)]
        public IActionResult CheckHealth()
        {
            return Ok("Healthy");
        }
    }
}