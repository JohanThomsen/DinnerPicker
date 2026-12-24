using DinnerPicker.Data;
using DinnerPicker.Data.Entities;
using DinnerPicker.Data.Picking;
using DinnerPicker.Web.Areas.Identity;
using DinnerPicker.Web.Favourites;
using DinnerPicker.Web.Picking;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using IPNetwork = System.Net.IPNetwork;

var builder = WebApplication.CreateBuilder(args);
var configuration = builder.Configuration;

var connectionString = configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException(
        "No database configured. Set ConnectionStrings:Default (environment variable ConnectionStrings__Default).");

builder.Services.AddDbContext<DinnerPickerDbContext>(options => options.UseDinnerPickerDatabase(connectionString));
builder.Services.AddHealthChecks().AddDbContextCheck<DinnerPickerDbContext>();
builder.Services.AddRazorPages();
builder.Services.AddScoped<PickSessionService>();

// Identity with its default UI (/Identity/Account/Login, Register, Manage) and cookie sign-in.
// Accounts need no confirmation, since nothing sends email yet.
builder.Services
    .AddDefaultIdentity<ApplicationUser>(options => options.User.RequireUniqueEmail = true)
    .AddEntityFrameworkStores<DinnerPickerDbContext>();
builder.Services.ConfigureAccounts();

// Google sign-in turns on by configuration alone: Authentication:Google:ClientId and ClientSecret.
if (configuration["Authentication:Google:ClientId"] is { Length: > 0 } googleClientId)
{
    builder.Services.AddAuthentication().AddGoogle(options =>
    {
        options.ClientId = googleClientId;
        options.ClientSecret = configuration["Authentication:Google:ClientSecret"]
            ?? throw new InvalidOperationException("Authentication:Google:ClientSecret is missing.");
    });
}

// The keys that protect sign-in cookies. In production, point this at a folder that survives restarts and
// deployments, or everyone is signed out each time.
if (configuration["DataProtection:KeysPath"] is { Length: > 0 } keysPath)
{
    builder.Services.AddDataProtection()
        .SetApplicationName("DinnerPicker")
        .PersistKeysToFileSystem(new DirectoryInfo(keysPath));
}

// nginx terminates TLS. Only loopback proxies are trusted by default; when the site runs in a container, nginx on
// the host arrives from Docker's bridge network, so that network has to be named.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    if (configuration["ForwardedHeaders:TrustedNetwork"] is { Length: > 0 } trustedNetwork)
    {
        options.KnownIPNetworks.Add(IPNetwork.Parse(trustedNetwork));
    }
});

var app = builder.Build();

if (configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<DinnerPickerDbContext>().Database.MigrateAsync();
}

app.UseForwardedHeaders();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    // nginx redirects http to https. The site itself only ever sees plain http from nginx.
    app.UseHsts();
}

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/healthz");
app.MapStaticAssets();
app.MapRazorPages().WithStaticAssets();
app.MapPickCount();
app.MapSwipes();
app.MapResults();
app.MapFavourites();

app.Run();
