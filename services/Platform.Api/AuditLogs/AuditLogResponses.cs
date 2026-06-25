using System.Text.Json;

namespace Platform.Api.AuditLogs;

public sealed record AuditLogResponse(
    Guid Id,
    string EventType,
    Guid? ActorUserId,
    string? ActorEmail,
    string? ActorDisplayName,
    Guid? BusinessUnitId,
    string? BusinessUnitName,
    Guid? AppCatalogItemId,
    string? AppKey,
    string? AppName,
    Guid? AppInstallationId,
    JsonElement Details,
    DateTimeOffset OccurredAt);
