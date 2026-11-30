namespace Workbench.Api.Game;

// Railway's servers run on UTC. Without converting, a chore done at 8 PM Central would count
// as tomorrow and break streaks. App:TimeZone is an IANA id such as "America/Chicago".
public class AppClock(IConfiguration config, TimeProvider time)
{
    private readonly TimeZoneInfo _zone = TimeZoneInfo.FindSystemTimeZoneById(config["App:TimeZone"] ?? "UTC");

    public DateTimeOffset Now => time.GetUtcNow();

    public DateOnly Today => LocalDate(Now);

    public DateTime LocalNow => TimeZoneInfo.ConvertTime(Now, _zone).DateTime;

    public DateOnly LocalDate(DateTimeOffset instant) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(instant, _zone).DateTime);
}
