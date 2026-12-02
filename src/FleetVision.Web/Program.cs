using Microsoft.AspNetCore.Identity;
using Serilog;
using FleetVision.Application.BackgroundServices;
using FleetVision.Application.Hubs;
using FleetVision.Application.Interfaces;
using FleetVision.Application.Services;
using FleetVision.Core.Entities;
using FleetVision.Infrastructure.Data;

var builder = WebApplication.CreateBuilder(args);

// Configure Serilog
Log.Logger = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .CreateLogger();

builder.Host.UseSerilog();

// Database & Identity Configuration (MongoDB primary with SQL Server / SQLite fallback)
builder.Services.AddFleetVisionDatabase(builder.Configuration);

builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.HttpOnly = true;
    options.ExpireTimeSpan = TimeSpan.FromDays(7);
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.SlidingExpiration = true;
});

// Authorization Policies + Global Fallback (must sign in/up before accessing UI)
builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
    options.AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"));
    options.AddPolicy("DriverOrAdmin", policy => policy.RequireRole("Admin", "Driver"));
});

// Application Services
builder.Services.AddHttpClient<IOsrmRoutingService, OsrmRoutingService>();
builder.Services.AddSingleton<IGpsSimulationManager, GpsSimulationManager>();
builder.Services.AddScoped<ITelemetryProcessingService, TelemetryProcessingService>();
builder.Services.AddHostedService<GpsSimulationBackgroundService>();

// Add MVC and SignalR
builder.Services.AddControllersWithViews()
    .AddNewtonsoftJson(options =>
    {
        options.SerializerSettings.ReferenceLoopHandling = Newtonsoft.Json.ReferenceLoopHandling.Ignore;
        options.SerializerSettings.ContractResolver = new Newtonsoft.Json.Serialization.CamelCasePropertyNamesContractResolver();
    });
builder.Services.AddSignalR();
builder.Services.AddEndpointsApiExplorer();

var app = builder.Build();

// Auto-seed Database on Startup
using (var scope = app.Services.CreateScope())
{
    try
    {
        await DbSeeder.SeedAsync(app.Services);
    }
    catch (Exception ex)
    {
        Log.Error(ex, "Database seeding failed on startup");
    }
}

// Configure HTTP request pipeline
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Dashboard/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapHub<VehicleTrackingHub>("/hubs/vehicleTracking");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Dashboard}/{action=Index}/{id?}");

app.Run();

public partial class Program { }

