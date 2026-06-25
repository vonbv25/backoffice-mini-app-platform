using Microsoft.EntityFrameworkCore;
using Procurement.Api.Authentication;
using Procurement.Api.Data;
using Procurement.Api.Entities;

namespace Procurement.Api.PurchaseRequests;

public sealed class PurchaseRequestService(ProcurementDbContext dbContext)
{
    public async Task<IReadOnlyCollection<PurchaseRequestResponse>> ListAsync(
        ProcurementAppTokenContext context,
        CancellationToken cancellationToken)
    {
        var query = dbContext.PurchaseRequests
            .AsNoTracking()
            .Include(request => request.Items)
            .Include(request => request.Approvals)
            .AsSplitQuery()
            .Where(request => request.BusinessUnitId == context.BusinessUnitId);
        var requests = dbContext.Database.IsSqlite()
            ? (await query.ToListAsync(cancellationToken))
                .OrderByDescending(request => request.CreatedAt)
                .ThenByDescending(request => request.Id)
                .ToArray()
            : await query
                .OrderByDescending(request => request.CreatedAt)
                .ThenByDescending(request => request.Id)
                .ToArrayAsync(cancellationToken);

        return requests.Select(ToResponse).ToArray();
    }

    public async Task<PurchaseRequestResult> GetAsync(
        Guid id,
        ProcurementAppTokenContext context,
        CancellationToken cancellationToken)
    {
        var response = await dbContext.PurchaseRequests
            .AsNoTracking()
            .Include(request => request.Items)
            .Include(request => request.Approvals)
            .AsSplitQuery()
            .Where(request => request.Id == id && request.BusinessUnitId == context.BusinessUnitId)
            .SingleOrDefaultAsync(cancellationToken);

        return response is null
            ? PurchaseRequestResult.NotFound(id)
            : PurchaseRequestResult.Success(ToResponse(response));
    }

    public async Task<PurchaseRequestResult> CreateAsync(
        CreatePurchaseRequestRequest request,
        ProcurementAppTokenContext context,
        CancellationToken cancellationToken)
    {
        var errors = PurchaseRequestValidator.ValidateCreate(request);
        if (errors.Count > 0)
        {
            return PurchaseRequestResult.Invalid(errors);
        }

        var id = Guid.NewGuid();
        var purchaseRequest = new PurchaseRequest
        {
            Id = id,
            BusinessUnitId = context.BusinessUnitId,
            RequesterUserId = context.UserId,
            RequestNumber = CreateRequestNumber(id),
            Title = request.Title!.Trim(),
            Description = NormalizeOptionalText(request.Description),
            Status = PurchaseRequestStatus.Draft
        };

        foreach (var item in request.Items!)
        {
            purchaseRequest.Items.Add(new PurchaseRequestItem
            {
                Description = item.Description!.Trim(),
                Quantity = item.Quantity,
                UnitPrice = item.UnitPrice,
                Currency = item.Currency!.Trim().ToUpperInvariant()
            });
        }

        dbContext.PurchaseRequests.Add(purchaseRequest);
        await dbContext.SaveChangesAsync(cancellationToken);

        return PurchaseRequestResult.Success(ToResponse(purchaseRequest));
    }

    public async Task<PurchaseRequestResult> SubmitAsync(
        Guid id,
        ProcurementAppTokenContext context,
        CancellationToken cancellationToken)
    {
        var purchaseRequest = await FindForMutationAsync(id, context.BusinessUnitId, cancellationToken);
        if (purchaseRequest is null)
        {
            return PurchaseRequestResult.NotFound(id);
        }

        if (purchaseRequest.RequesterUserId != context.UserId)
        {
            return PurchaseRequestResult.Forbidden("Only the requester can submit this purchase request.");
        }

        if (!string.Equals(purchaseRequest.Status, PurchaseRequestStatus.Draft, StringComparison.Ordinal))
        {
            return PurchaseRequestResult.Conflict("Only draft purchase requests can be submitted.");
        }

        purchaseRequest.Status = PurchaseRequestStatus.Submitted;
        purchaseRequest.SubmittedAt = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);

        return PurchaseRequestResult.Success(ToResponse(purchaseRequest));
    }

    public Task<PurchaseRequestResult> ApproveAsync(
        Guid id,
        PurchaseRequestDecisionRequest? request,
        ProcurementAppTokenContext context,
        CancellationToken cancellationToken) =>
        DecideAsync(
            id,
            request,
            context,
            ProcurementApprovalDecision.Approved,
            PurchaseRequestStatus.Approved,
            cancellationToken);

    public Task<PurchaseRequestResult> RejectAsync(
        Guid id,
        PurchaseRequestDecisionRequest? request,
        ProcurementAppTokenContext context,
        CancellationToken cancellationToken) =>
        DecideAsync(
            id,
            request,
            context,
            ProcurementApprovalDecision.Rejected,
            PurchaseRequestStatus.Rejected,
            cancellationToken);

    private async Task<PurchaseRequestResult> DecideAsync(
        Guid id,
        PurchaseRequestDecisionRequest? request,
        ProcurementAppTokenContext context,
        string decision,
        string nextStatus,
        CancellationToken cancellationToken)
    {
        var errors = PurchaseRequestValidator.ValidateDecision(request);
        if (errors.Count > 0)
        {
            return PurchaseRequestResult.Invalid(errors);
        }

        var purchaseRequest = await FindForMutationAsync(id, context.BusinessUnitId, cancellationToken);
        if (purchaseRequest is null)
        {
            return PurchaseRequestResult.NotFound(id);
        }

        if (!string.Equals(purchaseRequest.Status, PurchaseRequestStatus.Submitted, StringComparison.Ordinal))
        {
            return PurchaseRequestResult.Conflict("Only submitted purchase requests can be approved or rejected.");
        }

        var now = DateTimeOffset.UtcNow;
        purchaseRequest.Status = nextStatus;
        purchaseRequest.Approvals.Add(new ProcurementApproval
        {
            ApproverUserId = context.UserId,
            Decision = decision,
            Comments = NormalizeOptionalText(request?.Comments),
            DecidedAt = now
        });

        await dbContext.SaveChangesAsync(cancellationToken);

        return PurchaseRequestResult.Success(ToResponse(purchaseRequest));
    }

    private async Task<PurchaseRequest?> FindForMutationAsync(
        Guid id,
        Guid businessUnitId,
        CancellationToken cancellationToken) =>
        await dbContext.PurchaseRequests
            .Include(request => request.Items)
            .Include(request => request.Approvals)
            .SingleOrDefaultAsync(
                request => request.Id == id && request.BusinessUnitId == businessUnitId,
                cancellationToken);

    private static string CreateRequestNumber(Guid id) =>
        $"PR-{DateTimeOffset.UtcNow:yyyyMMdd}-{id.ToString("N")[..8].ToUpperInvariant()}";

    private static string? NormalizeOptionalText(string? value)
    {
        var trimmed = value?.Trim();

        return string.IsNullOrWhiteSpace(trimmed) ? null : trimmed;
    }

    private static PurchaseRequestResponse ToResponse(PurchaseRequest request) =>
        new(
            request.Id,
            request.RequestNumber,
            request.BusinessUnitId,
            request.RequesterUserId,
            request.Title,
            request.Description,
            request.Status,
            request.SubmittedAt,
            request.CreatedAt,
            request.UpdatedAt,
            request.Items
                .OrderBy(item => item.CreatedAt)
                .ThenBy(item => item.Id)
                .Select(item => new PurchaseRequestItemResponse(
                    item.Id,
                    item.Description,
                    item.Quantity,
                    item.UnitPrice,
                    item.Currency))
                .ToArray(),
            request.Approvals
                .OrderBy(approval => approval.CreatedAt)
                .ThenBy(approval => approval.Id)
                .Select(approval => new ProcurementApprovalResponse(
                    approval.Id,
                    approval.ApproverUserId,
                    approval.Decision,
                    approval.Comments,
                    approval.DecidedAt))
                .ToArray());
}
