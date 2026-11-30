using Workbench.Shared;

namespace Workbench.Api.Data;

public class TaskItem
{
    public int Id { get; set; }
    public string Title { get; set; } = "";
    public TaskKind Kind { get; set; }
    public string Skill { get; set; } = "";
    public int Xp { get; set; }
    public Weekdays Repeats { get; set; }   // None = one-off task
    public DateOnly? DueDate { get; set; }  // one-off tasks only
    public TimeOnly? RemindAt { get; set; } // local time; push reminder on due days if not done yet
    public bool IsArchived { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public TaskItemDto ToDto() => new(Id, Title, Kind, Skill, Xp, Repeats, DueDate, RemindAt);
}

// Append-only: rows are never updated or deleted. Undo appends a reversal that points at the original.
public class ActivityEvent
{
    public long Id { get; set; }
    public DateTimeOffset OccurredAt { get; set; }
    public string Kind { get; set; } = "";
    public string Skill { get; set; } = "";
    public int Xp { get; set; }
    public int? TaskItemId { get; set; }
    public int? StudyTopicId { get; set; }
    public int? Minutes { get; set; }
    public string? Note { get; set; }
    public long? ReversesEventId { get; set; }
}

public static class EventKinds
{
    public const string TaskCompleted = "task.completed";
    public const string StudySession = "study.session";
    public const string Reversal = "reversal";
}

public class StudyTopic
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public TopicStatus Status { get; set; }
    public int SortOrder { get; set; }
}

// One row per browser/phone that has allowed notifications.
public class PushDevice
{
    public int Id { get; set; }
    public string Endpoint { get; set; } = "";  // URL on Google's push service, unique per device
    public string P256dh { get; set; } = "";    // device's public key: payloads are encrypted to it
    public string Auth { get; set; } = "";      // shared secret for that encryption
    public DateTimeOffset CreatedAt { get; set; }
}

// The server's VAPID key pair, generated once on first startup. Stays in the database so
// existing phone subscriptions keep working across deploys.
public class VapidKeyPair
{
    public int Id { get; set; }
    public string PublicKey { get; set; } = "";
    public string PrivateKey { get; set; } = "";
}

// Single row of user preferences (single-user app).
public class NotificationSettings
{
    public int Id { get; set; }
    public bool MorningDigestEnabled { get; set; } = true;
    public TimeOnly MorningDigestAt { get; set; } = new(7, 30);
    public bool StreakSaverEnabled { get; set; } = true;
    public TimeOnly StreakSaverAt { get; set; } = new(20, 0);

    public NotificationSettingsDto ToDto() => new(MorningDigestEnabled, MorningDigestAt, StreakSaverEnabled, StreakSaverAt);
}

// Idempotency log: a notification's key (e.g. "digest:2026-12-01") is inserted before sending,
// and the unique index makes a second insert fail, so restarts or overlapping ticks never double-send.
public class NotificationLog
{
    public long Id { get; set; }
    public string Key { get; set; } = "";
    public DateTimeOffset SentAt { get; set; }
}
