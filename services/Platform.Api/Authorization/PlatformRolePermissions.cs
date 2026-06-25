namespace Platform.Api.Authorization;

public static class PlatformRolePermissions
{
    public static IReadOnlyCollection<string> GetPermissions(IReadOnlyCollection<string> roles)
    {
        var permissions = new HashSet<string>(StringComparer.Ordinal);

        if (roles.Contains(PlatformRoles.User, StringComparer.Ordinal))
        {
            permissions.Add(PlatformPermissions.AccessPlatform);
        }

        if (roles.Contains(PlatformRoles.Admin, StringComparer.Ordinal))
        {
            permissions.Add(PlatformPermissions.AccessPlatform);
            permissions.Add(PlatformPermissions.AdministerPlatform);
            permissions.Add(PlatformPermissions.ManageTenant);
        }

        if (roles.Contains(PlatformRoles.TenantAdmin, StringComparer.Ordinal))
        {
            permissions.Add(PlatformPermissions.AccessPlatform);
            permissions.Add(PlatformPermissions.ManageTenant);
        }

        return permissions.Order(StringComparer.Ordinal).ToArray();
    }
}
