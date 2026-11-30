namespace Workbench.Shared;

public record NotificationSettingsDto(bool MorningDigestEnabled, TimeOnly MorningDigestAt, bool StreakSaverEnabled, TimeOnly StreakSaverAt);

public record PushPublicKeyDto(string PublicKey);

public record PushTestResultDto(int DevicesReached);

public class PushSubscriptionInput
{
    public string Endpoint { get; set; } = "";
    public string P256dh { get; set; } = "";
    public string Auth { get; set; } = "";
}
