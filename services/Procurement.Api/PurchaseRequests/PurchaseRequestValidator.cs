namespace Procurement.Api.PurchaseRequests;

public static class PurchaseRequestValidator
{
    public static IReadOnlyDictionary<string, string[]> ValidateCreate(CreatePurchaseRequestRequest? request)
    {
        var errors = new Dictionary<string, string[]>();

        if (request is null)
        {
            errors["request"] = ["Request body is required."];
            return errors;
        }

        if (string.IsNullOrWhiteSpace(request.Title))
        {
            errors["title"] = ["Title is required."];
        }
        else if (request.Title.Trim().Length > 200)
        {
            errors["title"] = ["Title must be 200 characters or fewer."];
        }

        if (request.Description?.Trim().Length > 2000)
        {
            errors["description"] = ["Description must be 2000 characters or fewer."];
        }

        if (request.Items is null || request.Items.Count == 0)
        {
            errors["items"] = ["At least one purchase request item is required."];
            return errors;
        }

        var index = 0;
        foreach (var item in request.Items)
        {
            ValidateItem(item, index, errors);
            index++;
        }

        return errors;
    }

    public static IReadOnlyDictionary<string, string[]> ValidateDecision(PurchaseRequestDecisionRequest? request)
    {
        var errors = new Dictionary<string, string[]>();
        if (request?.Comments?.Trim().Length > 2000)
        {
            errors["comments"] = ["Comments must be 2000 characters or fewer."];
        }

        return errors;
    }

    private static void ValidateItem(
        CreatePurchaseRequestItemRequest item,
        int index,
        IDictionary<string, string[]> errors)
    {
        var prefix = $"items[{index}]";
        if (string.IsNullOrWhiteSpace(item.Description))
        {
            errors[$"{prefix}.description"] = ["Description is required."];
        }
        else if (item.Description.Trim().Length > 500)
        {
            errors[$"{prefix}.description"] = ["Description must be 500 characters or fewer."];
        }

        if (item.Quantity <= 0)
        {
            errors[$"{prefix}.quantity"] = ["Quantity must be greater than zero."];
        }

        if (item.UnitPrice < 0)
        {
            errors[$"{prefix}.unitPrice"] = ["Unit price cannot be negative."];
        }

        if (string.IsNullOrWhiteSpace(item.Currency))
        {
            errors[$"{prefix}.currency"] = ["Currency is required."];
        }
        else if (item.Currency.Trim().Length != 3)
        {
            errors[$"{prefix}.currency"] = ["Currency must be a 3-letter ISO currency code."];
        }
    }
}
