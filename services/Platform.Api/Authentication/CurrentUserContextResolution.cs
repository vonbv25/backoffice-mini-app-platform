namespace Platform.Api.Authentication;

public enum CurrentUserContextResolutionStatus
{
    Success,
    DevelopmentAuthenticationDisabled,
    MissingDevelopmentUserHeader,
    UnknownDevelopmentUser
}

public sealed record CurrentUserContextResolution(
    CurrentUserContextResolutionStatus Status,
    CurrentUserContext? UserContext,
    string Title,
    string Detail)
{
    public static CurrentUserContextResolution Success(CurrentUserContext userContext) =>
        new(
            CurrentUserContextResolutionStatus.Success,
            userContext,
            Title: string.Empty,
            Detail: string.Empty);

    public static CurrentUserContextResolution Failure(
        CurrentUserContextResolutionStatus status,
        string title,
        string detail) =>
        new(status, UserContext: null, title, detail);
}
