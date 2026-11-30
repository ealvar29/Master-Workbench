using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Workbench.Api.Data;

public class WorkbenchDbContext(DbContextOptions<WorkbenchDbContext> options)
    : DbContext(options), IDataProtectionKeyContext
{
    // Login cookies are encrypted with these keys. Storing them in Postgres keeps you
    // logged in across Railway redeploys (the container's disk is wiped on every deploy).
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    public DbSet<TaskItem> TaskItems => Set<TaskItem>();
    public DbSet<ActivityEvent> ActivityEvents => Set<ActivityEvent>();
    public DbSet<StudyTopic> StudyTopics => Set<StudyTopic>();
    public DbSet<PushDevice> PushDevices => Set<PushDevice>();
    public DbSet<VapidKeyPair> VapidKeyPairs => Set<VapidKeyPair>();
    public DbSet<NotificationSettings> NotificationSettings => Set<NotificationSettings>();
    public DbSet<NotificationLog> NotificationLogs => Set<NotificationLog>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<TaskItem>(e =>
        {
            e.Property(t => t.Title).HasMaxLength(200);
            e.Property(t => t.Skill).HasMaxLength(50);
            e.Property(t => t.Kind).HasConversion<string>().HasMaxLength(20);
        });

        model.Entity<ActivityEvent>(e =>
        {
            e.Property(a => a.Kind).HasMaxLength(50);
            e.Property(a => a.Skill).HasMaxLength(50);
            e.Property(a => a.Note).HasMaxLength(500);
            e.HasIndex(a => a.OccurredAt);
            // An event can be reversed at most once; the database enforces it, not just the code.
            e.HasIndex(a => a.ReversesEventId).IsUnique();
        });

        model.Entity<StudyTopic>(e =>
        {
            e.Property(t => t.Name).HasMaxLength(200);
            e.Property(t => t.Status).HasConversion<string>().HasMaxLength(20);
        });

        model.Entity<PushDevice>(e =>
        {
            e.Property(d => d.Endpoint).HasMaxLength(1000);
            e.Property(d => d.P256dh).HasMaxLength(200);
            e.Property(d => d.Auth).HasMaxLength(100);
            e.HasIndex(d => d.Endpoint).IsUnique();
        });

        model.Entity<NotificationLog>(e =>
        {
            e.Property(l => l.Key).HasMaxLength(200);
            e.HasIndex(l => l.Key).IsUnique();
        });
    }
}
