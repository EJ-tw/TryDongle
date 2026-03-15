using TryDongle.Services;
using Microsoft.AspNetCore.Mvc;

namespace TryDongle.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class UnlockedController(
        IUnlockedService unlockedService,
        ILicenseService licenseService) : ControllerBase
    {
        private readonly IUnlockedService _unlockedService = unlockedService;
        private readonly ILicenseService _licenseService = licenseService;

        [HttpGet]
        public IActionResult Get()
        {
            string data = _unlockedService.GetData();
            return Ok(data);
        }

        [HttpPost("relogin")]
        public IActionResult ReLogin()
        {
            _licenseService.Logout();
            bool loginResult = _licenseService.Login();
            if (loginResult)
            {
                return Ok("Re-login successful.");
            }
            else
            {
                return StatusCode(500, "Re-login failed.");
            }
        }
    }
}