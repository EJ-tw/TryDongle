using TryDongle.Middleware;
using TryDongle.Services;
using System.Runtime.InteropServices;
using TryDongle.Models.Options;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();
builder.Logging.AddSimpleConsole();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

builder.Services.AddSingleton<ILockedService, LockedService>();
builder.Services.AddSingleton<IUnlockedService, UnlockedService>();
bool licenseEnabled = builder.Configuration.GetValue<bool>("License:Enabled");
if (licenseEnabled)
{
	builder.Services.Configure<LicenseHeartbeatOptions>(builder.Configuration.GetSection("License:Heartbeat"));
	builder.Services.Configure<UsbMonitorOption>(builder.Configuration.GetSection("License:UsbMonitor"));

	builder.Services.Configure<LicenseGateOptions>(builder.Configuration.GetSection("License:Gate"));

	builder.Services.AddSingleton<ILicenseStatusStore, LicenseStatusStore>();
	builder.Services.AddSingleton<ILicenseService, LicenseService>();
	builder.Services.AddSingleton<IUsbEventHandler, UsbEventHandler>();
	if (RuntimeInformation.IsOSPlatform(OSPlatform.Linux))
	{
		builder.Services.AddSingleton<IUsbWatcher, LinuxUsbWatcher>();
	}
	else
	{
		if(RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
		{
			builder.Services.AddSingleton<IUsbWatcher, DummyUsbWatcher>();
		}
		else
		{
			builder.Services.AddSingleton<IUsbWatcher, DummyUsbWatcher>();
		}
	}
	// Background Services
	builder.Services.AddHostedService<LicenseHeartbeatService>();
}

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();

app.MapControllers();

if (licenseEnabled)
{
	app.UseMiddleware<LicenseGateMiddleware>();
}

app.Run();
