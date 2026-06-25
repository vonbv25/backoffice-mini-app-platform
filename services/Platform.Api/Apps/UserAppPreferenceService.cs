using Microsoft.EntityFrameworkCore;
using Platform.Api.Authentication;
using Platform.Api.Data;
using Platform.Api.Entities;

namespace Platform.Api.Apps;

public sealed class UserAppPreferenceService(
    PlatformDbContext dbContext,
    AppVisibilityService appVisibilityService)
{
    public async Task<UserAppPreferenceResult> AddAsync(
        Guid appId,
        CurrentUserContext currentUser,
        CancellationToken cancellationToken) =>
        await SetStatusAsync(appId, currentUser, UserAppPreferenceStatuses.Added, cancellationToken);

    public async Task<UserAppPreferenceResult> RemoveAsync(
        Guid appId,
        CurrentUserContext currentUser,
        CancellationToken cancellationToken) =>
        await SetStatusAsync(appId, currentUser, UserAppPreferenceStatuses.Removed, cancellationToken);

    public async Task<UserAppPreferenceResult> AddShortcutAsync(
        Guid appId,
        CurrentUserContext currentUser,
        CancellationToken cancellationToken)
    {
        var preference = await GetVisibleLibraryPreferenceAsync(appId, currentUser, cancellationToken);
        if (preference.Status != UserAppPreferenceResultStatus.Updated || preference.PreferenceEntity is null)
        {
            return preference.ToResult(appId);
        }

        if (!preference.PreferenceEntity.IsShortcut)
        {
            var nextOrder = await dbContext.UserAppPreferences
                .Where(item =>
                    item.UserId == currentUser.UserId
                    && item.Status == UserAppPreferenceStatuses.Added
                    && item.IsShortcut)
                .Select(item => item.ShortcutSortOrder)
                .MaxAsync(cancellationToken) ?? -1;

            preference.PreferenceEntity.IsShortcut = true;
            preference.PreferenceEntity.ShortcutSortOrder = nextOrder + 1;
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        return UserAppPreferenceResult.Updated(ToResponse(preference.PreferenceEntity));
    }

    public async Task<UserAppPreferenceResult> RemoveShortcutAsync(
        Guid appId,
        CurrentUserContext currentUser,
        CancellationToken cancellationToken)
    {
        var preference = await GetVisibleLibraryPreferenceAsync(appId, currentUser, cancellationToken);
        if (preference.Status != UserAppPreferenceResultStatus.Updated || preference.PreferenceEntity is null)
        {
            return preference.ToResult(appId);
        }

        preference.PreferenceEntity.IsShortcut = false;
        preference.PreferenceEntity.ShortcutSortOrder = null;
        await dbContext.SaveChangesAsync(cancellationToken);

        return UserAppPreferenceResult.Updated(ToResponse(preference.PreferenceEntity));
    }

    public async Task<UserAppShortcutOrderResult> UpdateShortcutOrderAsync(
        IReadOnlyCollection<Guid> appIds,
        CurrentUserContext currentUser,
        CancellationToken cancellationToken)
    {
        var distinctAppIds = appIds.Distinct().ToArray();
        if (distinctAppIds.Length != appIds.Count)
        {
            return UserAppShortcutOrderResult.Invalid(new Dictionary<string, string[]>
            {
                ["appIds"] = ["Shortcut app IDs must be unique."]
            });
        }

        var preferences = await dbContext.UserAppPreferences
            .Where(preference =>
                preference.UserId == currentUser.UserId
                && preference.Status == UserAppPreferenceStatuses.Added
                && preference.IsShortcut)
            .ToArrayAsync(cancellationToken);

        var shortcutAppIds = preferences
            .Select(preference => preference.AppCatalogItemId)
            .ToHashSet();

        if (distinctAppIds.Length != preferences.Length || distinctAppIds.Any(appId => !shortcutAppIds.Contains(appId)))
        {
            return UserAppShortcutOrderResult.Invalid(new Dictionary<string, string[]>
            {
                ["appIds"] = ["Order must include each current app shortcut exactly once."]
            });
        }

        var orderByAppId = distinctAppIds
            .Select((appId, index) => new { appId, index })
            .ToDictionary(item => item.appId, item => item.index);

        foreach (var preference in preferences)
        {
            preference.ShortcutSortOrder = orderByAppId[preference.AppCatalogItemId];
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return UserAppShortcutOrderResult.Updated();
    }

    private async Task<UserAppPreferenceResult> SetStatusAsync(
        Guid appId,
        CurrentUserContext currentUser,
        string status,
        CancellationToken cancellationToken)
    {
        var appExists = await dbContext.AppCatalogItems
            .AsNoTracking()
            .AnyAsync(app => app.Id == appId && app.IsEnabled, cancellationToken);
        if (!appExists)
        {
            return UserAppPreferenceResult.AppNotFound();
        }

        var isVisible = await appVisibilityService.IsAppVisibleToCurrentUserAsync(appId, currentUser, cancellationToken);
        if (!isVisible)
        {
            return UserAppPreferenceResult.AppNotVisible();
        }

        var preference = await dbContext.UserAppPreferences
            .SingleOrDefaultAsync(item =>
                item.UserId == currentUser.UserId
                && item.AppCatalogItemId == appId,
                cancellationToken);

        if (preference is null)
        {
            preference = new UserAppPreference
            {
                Id = Guid.NewGuid(),
                UserId = currentUser.UserId,
                AppCatalogItemId = appId,
                Status = status
            };

            dbContext.UserAppPreferences.Add(preference);
        }
        else
        {
            preference.Status = status;
        }

        if (status == UserAppPreferenceStatuses.Removed)
        {
            preference.IsShortcut = false;
            preference.ShortcutSortOrder = null;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return UserAppPreferenceResult.Updated(ToResponse(preference));
    }

    private async Task<ResolvedPreference> GetVisibleLibraryPreferenceAsync(
        Guid appId,
        CurrentUserContext currentUser,
        CancellationToken cancellationToken)
    {
        var appExists = await dbContext.AppCatalogItems
            .AsNoTracking()
            .AnyAsync(app => app.Id == appId && app.IsEnabled, cancellationToken);
        if (!appExists)
        {
            return new(UserAppPreferenceResultStatus.AppNotFound);
        }

        var isVisible = await appVisibilityService.IsAppVisibleToCurrentUserAsync(appId, currentUser, cancellationToken);
        if (!isVisible)
        {
            return new(UserAppPreferenceResultStatus.AppNotVisible);
        }

        var preference = await dbContext.UserAppPreferences
            .SingleOrDefaultAsync(item =>
                item.UserId == currentUser.UserId
                && item.AppCatalogItemId == appId,
                cancellationToken);

        return preference is { Status: UserAppPreferenceStatuses.Added }
            ? new(UserAppPreferenceResultStatus.Updated, preference)
            : new(UserAppPreferenceResultStatus.AppNotInLibrary);
    }

    private static UserAppPreferenceResponse ToResponse(UserAppPreference preference) =>
        new(
            AppId: preference.AppCatalogItemId,
            IsAdded: preference.Status == UserAppPreferenceStatuses.Added,
            Status: preference.Status,
            IsShortcut: preference.IsShortcut,
            ShortcutSortOrder: preference.ShortcutSortOrder);

    private sealed record ResolvedPreference(
        UserAppPreferenceResultStatus Status,
        UserAppPreference? PreferenceEntity = null)
    {
        public UserAppPreferenceResult ToResult(Guid appId) =>
            Status switch
            {
                UserAppPreferenceResultStatus.AppNotFound => UserAppPreferenceResult.AppNotFound(),
                UserAppPreferenceResultStatus.AppNotVisible => UserAppPreferenceResult.AppNotVisible(),
                UserAppPreferenceResultStatus.AppNotInLibrary => UserAppPreferenceResult.AppNotInLibrary(appId),
                _ => UserAppPreferenceResult.Updated(ToResponse(PreferenceEntity!))
            };
    }
}

public sealed record UserAppPreferenceResponse(
    Guid AppId,
    bool IsAdded,
    string Status,
    bool IsShortcut,
    int? ShortcutSortOrder);

public sealed record UserAppPreferenceResult(
    UserAppPreferenceResultStatus Status,
    UserAppPreferenceResponse? Preference = null)
{
    public static UserAppPreferenceResult Updated(UserAppPreferenceResponse preference) =>
        new(UserAppPreferenceResultStatus.Updated, preference);

    public static UserAppPreferenceResult AppNotFound() =>
        new(UserAppPreferenceResultStatus.AppNotFound);

    public static UserAppPreferenceResult AppNotVisible() =>
        new(UserAppPreferenceResultStatus.AppNotVisible);

    public static UserAppPreferenceResult AppNotInLibrary(Guid appId) =>
        new(
            UserAppPreferenceResultStatus.AppNotInLibrary,
            new UserAppPreferenceResponse(
                AppId: appId,
                IsAdded: false,
                Status: UserAppPreferenceStatuses.Removed,
                IsShortcut: false,
                ShortcutSortOrder: null));
}

public enum UserAppPreferenceResultStatus
{
    Updated,
    AppNotFound,
    AppNotVisible,
    AppNotInLibrary
}

public sealed record UserAppShortcutOrderResult(
    UserAppShortcutOrderResultStatus Status,
    IReadOnlyDictionary<string, string[]>? Errors = null)
{
    public static UserAppShortcutOrderResult Updated() =>
        new(UserAppShortcutOrderResultStatus.Updated);

    public static UserAppShortcutOrderResult Invalid(IReadOnlyDictionary<string, string[]> errors) =>
        new(UserAppShortcutOrderResultStatus.Invalid, errors);
}

public enum UserAppShortcutOrderResultStatus
{
    Updated,
    Invalid
}
