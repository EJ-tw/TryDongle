using TryDongle.Services;
using Microsoft.AspNetCore.Mvc;

namespace TryDongle.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class LockedController(ILockedService lockedService) : ControllerBase
    {
        private readonly ILockedService _lockedService = lockedService;

        [HttpGet]
        public IActionResult Get()
        {
            string data = _lockedService.GetData();
            return Ok(data);
        }
    }
}