using DocumentTracking.Api.Entities;

namespace DocumentTracking.Api.Documents;

public static class DocumentValidator
{
    public static IDictionary<string, string[]> ValidateCreate(CreateDocumentRequest request)
    {
        var errors = new Dictionary<string, string[]>();

        AddRequiredTextError(errors, nameof(request.Title), request.Title, 200);
        AddRequiredTextError(errors, nameof(request.DocumentType), request.DocumentType, 80);
        AddLengthError(errors, nameof(request.Description), request.Description, 2000);

        if (request.DueAt is not null && request.ReceivedAt is not null && request.DueAt < request.ReceivedAt)
        {
            errors[nameof(request.DueAt)] = ["Due date must be later than or equal to received date."];
        }

        return errors;
    }

    public static IDictionary<string, string[]> ValidateUpdate(UpdateDocumentRequest? request)
    {
        var errors = new Dictionary<string, string[]>();
        if (request is null)
        {
            errors["request"] = ["Update request is required."];
            return errors;
        }

        AddOptionalTextError(errors, nameof(request.Title), request.Title, 200);
        AddOptionalTextError(errors, nameof(request.DocumentType), request.DocumentType, 80);
        AddLengthError(errors, nameof(request.Description), request.Description, 2000);

        if (!string.IsNullOrWhiteSpace(request.Status) && !DocumentStatus.IsValid(request.Status))
        {
            errors[nameof(request.Status)] = ["Status must be received, in_review, approved, rejected, or archived."];
        }

        return errors;
    }

    private static void AddRequiredTextError(
        IDictionary<string, string[]> errors,
        string field,
        string? value,
        int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            errors[field] = [$"{field} is required."];
            return;
        }

        AddLengthError(errors, field, value, maxLength);
    }

    private static void AddOptionalTextError(
        IDictionary<string, string[]> errors,
        string field,
        string? value,
        int maxLength)
    {
        if (value is not null && string.IsNullOrWhiteSpace(value))
        {
            errors[field] = [$"{field} must not be empty."];
            return;
        }

        AddLengthError(errors, field, value, maxLength);
    }

    private static void AddLengthError(
        IDictionary<string, string[]> errors,
        string field,
        string? value,
        int maxLength)
    {
        if (value?.Trim().Length > maxLength)
        {
            errors[field] = [$"{field} must be {maxLength} characters or fewer."];
        }
    }
}
