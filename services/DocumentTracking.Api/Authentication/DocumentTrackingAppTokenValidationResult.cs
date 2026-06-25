namespace DocumentTracking.Api.Authentication;

public enum DocumentTrackingAppTokenValidationStatus
{
    Success,
    MissingToken,
    InvalidToken
}

public sealed record DocumentTrackingAppTokenValidationResult(
    DocumentTrackingAppTokenValidationStatus Status,
    DocumentTrackingAppTokenContext? Context = null,
    string? Error = null)
{
    public static DocumentTrackingAppTokenValidationResult Success(DocumentTrackingAppTokenContext context) =>
        new(DocumentTrackingAppTokenValidationStatus.Success, context);

    public static DocumentTrackingAppTokenValidationResult MissingToken(string error) =>
        new(DocumentTrackingAppTokenValidationStatus.MissingToken, Error: error);

    public static DocumentTrackingAppTokenValidationResult InvalidToken(string error) =>
        new(DocumentTrackingAppTokenValidationStatus.InvalidToken, Error: error);
}
