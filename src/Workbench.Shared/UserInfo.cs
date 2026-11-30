namespace Workbench.Shared;

public record UserInfo(bool IsAuthenticated, string? Name, string? Email, string? PictureUrl);
