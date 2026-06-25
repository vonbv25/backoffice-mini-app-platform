namespace Platform.Api.Apps;

public static class AppVisibilityScopeTypes
{
    public const string BusinessUnit = "BusinessUnit";

    public const string Role = "Role";

    public const string Team = "Team";

    public static bool IsValid(string scopeType) =>
        scopeType is BusinessUnit or Role or Team;
}
