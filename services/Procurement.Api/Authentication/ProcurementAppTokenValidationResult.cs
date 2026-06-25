namespace Procurement.Api.Authentication;

public enum ProcurementAppTokenValidationStatus
{
    Success,
    MissingToken,
    InvalidToken
}

public sealed record ProcurementAppTokenValidationResult(
    ProcurementAppTokenValidationStatus Status,
    ProcurementAppTokenContext? Context = null,
    string? Error = null)
{
    public static ProcurementAppTokenValidationResult Success(ProcurementAppTokenContext context) =>
        new(ProcurementAppTokenValidationStatus.Success, context);

    public static ProcurementAppTokenValidationResult MissingToken(string error) =>
        new(ProcurementAppTokenValidationStatus.MissingToken, Error: error);

    public static ProcurementAppTokenValidationResult InvalidToken(string error) =>
        new(ProcurementAppTokenValidationStatus.InvalidToken, Error: error);
}
