using System.Net;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using WebPush;
using Workbench.Api.Data;

namespace Workbench.Api.Notifications;

public class PushSender(WorkbenchDbContext db, PushKeyring keyring, ILogger<PushSender> logger)
{
    // WebPushClient wraps an HttpClient, so one shared instance avoids exhausting sockets.
    private static readonly WebPushClient Client = new();

    public async Task<int> SendAsync(PlannedNotification notification, CancellationToken ct = default)
    {
        var payload = JsonSerializer.Serialize(new
        {
            title = notification.Title,
            body = notification.Body,
            url = notification.Url,
            tag = notification.Key,
        });

        var sent = 0;
        foreach (var device in await db.PushDevices.ToListAsync(ct))
        {
            try
            {
                var subscription = new PushSubscription(device.Endpoint, device.P256dh, device.Auth);
                await Client.SendNotificationAsync(subscription, payload, keyring.Details, ct);
                sent++;
            }
            catch (WebPushException ex) when (ex.StatusCode is HttpStatusCode.Gone or HttpStatusCode.NotFound)
            {
                // The phone unsubscribed or the browser data was cleared; this endpoint will never work again.
                db.PushDevices.Remove(device);
                logger.LogInformation("Removed expired push device {DeviceId}", device.Id);
            }
            catch (WebPushException ex)
            {
                logger.LogWarning(ex, "Push to device {DeviceId} failed with {Status}", device.Id, ex.StatusCode);
            }
        }

        await db.SaveChangesAsync(ct);
        return sent;
    }
}
