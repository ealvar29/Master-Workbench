using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.EntityFrameworkCore;
using Workbench.Api.Data;
using Workbench.Api.Game;
using Workbench.Api.Notifications;
using Workbench.Shared;

namespace Workbench.Api.Endpoints;

public static class NotificationEndpoints
{
    public static void MapNotificationEndpoints(this RouteGroupBuilder api)
    {
        api.MapGet("/push/public-key", (PushKeyring keyring) => new PushPublicKeyDto(keyring.PublicKey));
        api.MapPost("/push/subscribe", Subscribe);
        api.MapPost("/push/unsubscribe", Unsubscribe);
        api.MapPost("/push/test", async (PushSender sender, AppClock clock) =>
        {
            var sent = await sender.SendAsync(new PlannedNotification(
                $"test:{clock.Now.ToUnixTimeSeconds()}", "Master Workbench", "Notifications are working 🎉"));
            return new PushTestResultDto(sent);
        });
        api.MapGet("/notifications/settings", async (WorkbenchDbContext db) => (await GetSettingsAsync(db)).ToDto());
        api.MapPut("/notifications/settings", UpdateSettings);
    }

    private static async Task<Results<NoContent, ValidationProblem>> Subscribe(PushSubscriptionInput input, WorkbenchDbContext db, AppClock clock)
    {
        // The server will POST to this URL later, so only accept a real HTTPS push-service endpoint.
        if (!Uri.TryCreate(input.Endpoint, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps
            || string.IsNullOrWhiteSpace(input.P256dh) || string.IsNullOrWhiteSpace(input.Auth))
            return TypedResults.ValidationProblem(new Dictionary<string, string[]> { ["Endpoint"] = ["Invalid push subscription."] });

        var device = await db.PushDevices.FirstOrDefaultAsync(d => d.Endpoint == input.Endpoint);
        if (device is null)
        {
            device = new PushDevice { Endpoint = input.Endpoint, CreatedAt = clock.Now };
            db.PushDevices.Add(device);
        }
        device.P256dh = input.P256dh;
        device.Auth = input.Auth;
        await db.SaveChangesAsync();
        return TypedResults.NoContent();
    }

    private static async Task<NoContent> Unsubscribe(PushSubscriptionInput input, WorkbenchDbContext db)
    {
        await db.PushDevices.Where(d => d.Endpoint == input.Endpoint).ExecuteDeleteAsync();
        return TypedResults.NoContent();
    }

    private static async Task<NotificationSettingsDto> UpdateSettings(NotificationSettingsDto input, WorkbenchDbContext db)
    {
        var settings = await GetSettingsAsync(db);
        settings.MorningDigestEnabled = input.MorningDigestEnabled;
        settings.MorningDigestAt = input.MorningDigestAt;
        settings.StreakSaverEnabled = input.StreakSaverEnabled;
        settings.StreakSaverAt = input.StreakSaverAt;
        await db.SaveChangesAsync();
        return settings.ToDto();
    }

    // Single-row table: created with defaults the first time it's read.
    internal static async Task<NotificationSettings> GetSettingsAsync(WorkbenchDbContext db)
    {
        var settings = await db.NotificationSettings.FirstOrDefaultAsync();
        if (settings is null)
        {
            settings = new NotificationSettings();
            db.NotificationSettings.Add(settings);
            await db.SaveChangesAsync();
        }
        return settings;
    }
}
