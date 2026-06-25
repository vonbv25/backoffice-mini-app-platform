namespace DocumentTracking.Api.Documents;

public enum DocumentResultStatus
{
    Success,
    NotFound,
    Invalid,
    Conflict
}

public sealed record DocumentResult(
    DocumentResultStatus Status,
    DocumentResponse? Document = null,
    string? Error = null,
    IDictionary<string, string[]>? ValidationErrors = null)
{
    public static DocumentResult Success(DocumentResponse document) =>
        new(DocumentResultStatus.Success, document);

    public static DocumentResult NotFound(Guid id) =>
        new(DocumentResultStatus.NotFound, Error: $"Document '{id}' was not found.");

    public static DocumentResult Conflict(string error) =>
        new(DocumentResultStatus.Conflict, Error: error);

    public static DocumentResult Invalid(IDictionary<string, string[]> validationErrors) =>
        new(DocumentResultStatus.Invalid, ValidationErrors: validationErrors);
}
