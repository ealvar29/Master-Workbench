using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Workbench.Api.Data;
using Workbench.Api.Endpoints;
using Workbench.Api.Game;
using Workbench.Api.Notifications;
using Workbench.Shared;

var builder = WebApplication.CreateBuilder(args);

// Railway tells the app which port to listen on through the PORT variable.
if (Environment.GetEnvironmentVariable("PORT") is { } port)
    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");

var connectionString = builder.Configuration["DATABASE_URL"]
    ?? builder.Configuration.GetConnectionString("Workbench")
    ?? throw new InvalidOperationException("Set DATABASE_URL or ConnectionStrings:Workbench.");

builder.Services.AddDbContext<WorkbenchDbContext>(o => o.UseNpgsql(ConnectionStrings.ToNpgsql(connectionString)));
builder.Services.AddDataProtection()
    .PersistKeysToDbContext<WorkbenchDbContext>()
    .SetApplicationName("Master-Workbench");

// Single-user app: only this Google account may sign in.
var allowedEmail = builder.Configuration["Auth:AllowedEmail"]
    ?? throw new InvalidOperationException("Set Auth:AllowedEmail.");

builder.Services
    // Cookie is the default for everything, so unauthenticated API calls get the cookie handler's 401.
    // Only /auth/login names Google explicitly.
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.ExpireTimeSpan = TimeSpan.FromDays(60);
        o.SlidingExpiration = true;
        // API calls get a 401 instead of a redirect to Google, so the PWA can show its own login button.
        o.Events.OnRedirectToLogin = ctx =>
        {
            ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        };
    })
    .AddGoogle(o =>
    {
        o.ClientId = builder.Configuration["Auth:Google:ClientId"]!;
        o.ClientSecret = builder.Configuration["Auth:Google:ClientSecret"]!;
        o.ClaimActions.MapJsonKey("picture", "picture");
        o.Events.OnTicketReceived = ctx =>
        {
            var email = ctx.Principal?.FindFirstValue(ClaimTypes.Email);
            if (!string.Equals(email, allowedEmail, StringComparison.OrdinalIgnoreCase))
            {
                ctx.Response.Redirect("/?denied=1");
                ctx.HandleResponse();
            }
            return Task.CompletedTask;
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<AppClock>();
builder.Services.AddSingleton<PushKeyring>();
builder.Services.AddScoped<PushSender>();
builder.Services.AddHostedService<ReminderService>();
builder.Services.AddHealthChecks().AddDbContextCheck<WorkbenchDbContext>();

// Railway terminates HTTPS at its proxy and forwards plain HTTP. Without this the app thinks
// it's on http://, and Google rejects the http:// redirect URI.
builder.Services.Configure<ForwardedHeadersOptions>(o =>
{
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    o.KnownIPNetworks.Clear();
    o.KnownProxies.Clear();
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<WorkbenchDbContext>();
    await db.Database.MigrateAsync();
    await app.Services.GetRequiredService<PushKeyring>().LoadAsync(db, $"mailto:{allowedEmail}");
}

app.UseForwardedHeaders();

if (app.Environment.IsDevelopment())
    app.UseWebAssemblyDebugging();

app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/auth/login", (string? returnUrl) =>
    Results.Challenge(new AuthenticationProperties { RedirectUri = returnUrl ?? "/" }, [GoogleDefaults.AuthenticationScheme]));

app.MapPost("/auth/logout", async (HttpContext ctx) =>
{
    await ctx.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return Results.Redirect("/");
});

app.MapGet("/api/me", (ClaimsPrincipal user) => user.Identity?.IsAuthenticated == true
    ? new UserInfo(true, user.FindFirstValue(ClaimTypes.Name), user.FindFirstValue(ClaimTypes.Email), user.FindFirstValue("picture"))
    : new UserInfo(false, null, null, null));

var api = app.MapGroup("/api").RequireAuthorization();
api.MapTaskEndpoints();
api.MapProgressEndpoints();
api.MapStudyEndpoints();
api.MapNotificationEndpoints();

app.MapHealthChecks("/health");

// .NET 10 publishes Blazor files with fingerprinted names (blazor.webassembly.<hash>.js).
// MapStaticAssets reads the build's endpoint manifest, so the plain name in index.html still resolves.
app.MapStaticAssets();

app.MapFallbackToFile("index.html");

app.Run();
