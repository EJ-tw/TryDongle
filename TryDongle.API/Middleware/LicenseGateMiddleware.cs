using System.Text.Json;
using Microsoft.Extensions.Options;
using TryDongle.Models.Options;
using TryDongle.Services;

namespace TryDongle.Middleware
{
    public class LicenseGateMiddleware(
        RequestDelegate next,
        ILicenseStatusStore statusStore,
        IOptions<LicenseHeartbeatOptions> heartbeatOptions,
        IOptions<LicenseGateOptions> gateOptions,
        ILogger<LicenseGateMiddleware> logger)
    {
        private readonly LicenseHeartbeatOptions _heartbeatOptions = heartbeatOptions.Value;
        private readonly LicenseGateOptions _gateOptions = gateOptions.Value;
        private readonly ILogger<LicenseGateMiddleware> _logger = logger;

        public async Task InvokeAsync(HttpContext context)
        {
            if (!_gateOptions.Enabled)
            {
                await next(context);
                return;
            }

            if (!IsProtectedPath(context.Request.Path))
            {
                await next(context);
                return;
            }

            var snapshot = statusStore.GetSnapshot();
            var isFresh = snapshot.LastCheckedAtUtc.HasValue
                          && DateTime.UtcNow - snapshot.LastCheckedAtUtc.Value
                          <= TimeSpan.FromSeconds(Math.Max(1, _heartbeatOptions.MaxStatusAgeSeconds));

            if (isFresh && snapshot.IsValid)
            {
                await next(context);
                return;
            }

            context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            context.Response.ContentType = "application/json";

            var response = new
            {
                error = "dongle_unavailable",
                message = "License dongle is unavailable."
            };

            await context.Response.WriteAsync(JsonSerializer.Serialize(response));
        }

        private bool IsProtectedPath(PathString path)
        {
            foreach (var prefix in _gateOptions.ProtectedPathPrefixes)
            {
                if (!string.IsNullOrWhiteSpace(prefix) && path.StartsWithSegments(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }

            return false;
        }
    }
}