namespace Platform.Api.AppCatalog;

public enum AppCatalogItemLookupStatus
{
    Found,
    AppNotFound,
    BusinessUnitNotFound
}

public sealed record AppCatalogItemLookupResult(
    AppCatalogItemLookupStatus Status,
    AppCatalogItemResponse? App)
{
    public static AppCatalogItemLookupResult Found(AppCatalogItemResponse app) =>
        new(AppCatalogItemLookupStatus.Found, app);

    public static AppCatalogItemLookupResult AppNotFound() =>
        new(AppCatalogItemLookupStatus.AppNotFound, App: null);

    public static AppCatalogItemLookupResult BusinessUnitNotFound() =>
        new(AppCatalogItemLookupStatus.BusinessUnitNotFound, App: null);
}
