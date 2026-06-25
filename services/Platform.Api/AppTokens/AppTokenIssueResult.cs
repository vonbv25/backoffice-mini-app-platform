namespace Platform.Api.AppTokens;

public enum AppTokenIssueResultStatus
{
    Issued,
    AppNotFound,
    AppNotInstalledForUser
}

public sealed record AppTokenIssueResult(
    AppTokenIssueResultStatus Status,
    AppTokenIssueResponse? Token = null)
{
    public static AppTokenIssueResult Issued(AppTokenIssueResponse token) =>
        new(AppTokenIssueResultStatus.Issued, token);

    public static AppTokenIssueResult AppNotFound() =>
        new(AppTokenIssueResultStatus.AppNotFound);

    public static AppTokenIssueResult AppNotInstalledForUser() =>
        new(AppTokenIssueResultStatus.AppNotInstalledForUser);
}
