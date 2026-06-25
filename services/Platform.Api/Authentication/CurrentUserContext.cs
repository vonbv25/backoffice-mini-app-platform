namespace Platform.Api.Authentication;

public sealed record CurrentUserContext(
    Guid UserId,
    string Email,
    string DisplayName,
    IReadOnlyCollection<BusinessUnitContext> BusinessUnits,
    IReadOnlyCollection<TeamContext> Teams,
    IReadOnlyCollection<Guid> TenantAdminBusinessUnitIds,
    IReadOnlyCollection<string> Roles,
    IReadOnlyCollection<string> Permissions)
{
    public CurrentUserContext(
        Guid UserId,
        string Email,
        string DisplayName,
        IReadOnlyCollection<BusinessUnitContext> BusinessUnits,
        IReadOnlyCollection<TeamContext> Teams,
        IReadOnlyCollection<string> Roles,
        IReadOnlyCollection<string> Permissions)
        : this(
            UserId,
            Email,
            DisplayName,
            BusinessUnits,
            Teams,
            [],
            Roles,
            Permissions)
    {
    }
}

public sealed record BusinessUnitContext(
    Guid Id,
    string Code,
    string Name);

public sealed record TeamContext(
    Guid Id,
    string Name,
    Guid BusinessUnitId,
    string BusinessUnitCode,
    string BusinessUnitName);
