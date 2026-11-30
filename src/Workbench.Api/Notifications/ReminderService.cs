using Microsoft.EntityFrameworkCore;
using Workbench.Api.Data;
using Workbench.Api.Endpoints;
using Workbench.Api.Game;

namespace Workbench.Api.Notifications;

// Runs inside the web app on Railway, so reminders arrive even when the PWA and your PC are closed.
public class ReminderService(IServiceScopeFactory scopes, IConfiguration config, ILogger<ReminderService> logger)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1));
        do
        {
            try
            {
                await TickAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // One bad tick (e.g. a database blip) must not kill the loop for the rest of the app's life.
                logger.LogError(ex, "Reminder tick failed");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task TickAsync(CancellationToken ct)
    {
        // BackgroundService is a singleton but DbContext is scoped, so each tick gets its own scope.
        using var scope = scopes.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<WorkbenchDbContext>();
        var clock = scope.ServiceProvider.GetRequiredService<AppClock>();

        if (!await db.PushDevices.AnyAsync(ct))
            return;

        var today = clock.Today;
        var ledger = await ActivityLedger.LoadAsync(db, clock);
        var tasks = await db.TaskItems.Where(t => !t.IsArchived).ToListAsync(ct);
        var context = new ReminderContext(
            clock.LocalNow,
            await NotificationEndpoints.GetSettingsAsync(db),
            TodayPlanner.Plan(tasks, ledger, today),
            Streaks.Current(ledger.ActiveDays, today),
            ledger.ActiveDays.Contains(today),
            StudyEndpoints.ExamDate(config).DayNumber - today.DayNumber);

        var sender = scope.ServiceProvider.GetRequiredService<PushSender>();
        foreach (var notification in ReminderPlanner.Due(context))
        {
            if (await TryClaimAsync(db, notification.Key, clock.Now, ct))
                await sender.SendAsync(notification, ct);
        }
    }

    // Record the key first; the unique index rejects a second claim, so a notification is sent at most once.
    private static async Task<bool> TryClaimAsync(WorkbenchDbContext db, string key, DateTimeOffset now, CancellationToken ct)
    {
        if (await db.NotificationLogs.AnyAsync(l => l.Key == key, ct))
            return false;

        db.NotificationLogs.Add(new NotificationLog { Key = key, SentAt = now });
        try
        {
            await db.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateException)
        {
            db.ChangeTracker.Clear();
            return false;
        }
    }
}
