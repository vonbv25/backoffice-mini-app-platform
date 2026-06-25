using Microsoft.EntityFrameworkCore;
using Platform.Api.AppCatalog;
using Platform.Api.AppInstallations;
using Platform.Api.AppManifests;
using Platform.Api.AppTokens;
using Platform.Api.Apps;
using Platform.Api.Authentication;
using Platform.Api.AuditLogs;
using Platform.Api.Authorization;
using Platform.Api.Data;
using Platform.Api.Operations;
using Platform.Api.Tenants;
using Platform.Api.Widgets;
using Platform.Api.Workspaces;
using Platform.Auth;

const string PlatformShellCorsPolicy = "PlatformShell";

var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole(options =>
{
    options.IncludeScopes = true;
});

builder.Services.AddCors(options =>
{
    var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];

    options.AddPolicy(PlatformShellCorsPolicy, policy =>
    {
        if (allowedOrigins.Length > 0)
        {
            policy
                .WithOrigins(allowedOrigins)
                .AllowAnyHeader()
                .AllowAnyMethod();
        }
    });
});

var databaseProvider = builder.Configuration["Database:Provider"];
var useInMemoryDatabase = string.Equals(databaseProvider, "InMemory", StringComparison.OrdinalIgnoreCase);
var useSqliteDatabase = string.Equals(databaseProvider, "Sqlite", StringComparison.OrdinalIgnoreCase);
var platformConnectionString = useInMemoryDatabase
    ? null
    : builder.Configuration.GetConnectionString("Platform")
        ?? throw new InvalidOperationException("Connection string 'Platform' is not configured.");
var appTokenPrivateKeyConfigured = !string.IsNullOrWhiteSpace(
    builder.Configuration[$"{PlatformAppTokenOptions.SectionName}:SigningKey:PrivateKeyPem"]);

builder.Services.AddDbContext<PlatformDbContext>(options =>
{
    if (useInMemoryDatabase)
    {
        options.UseInMemoryDatabase("PlatformPoc");
        return;
    }

    if (useSqliteDatabase)
    {
        options.UseSqlite(platformConnectionString);
        return;
    }

    options.UseNpgsql(platformConnectionString);
});
builder.Services.Configure<DevelopmentAuthenticationOptions>(
    builder.Configuration.GetSection(DevelopmentAuthenticationOptions.SectionName));
builder.Services.AddScoped<ICurrentUserContextResolver, DevelopmentUserContextResolver>();
builder.Services.AddScoped<AdminAppCatalogService>();
builder.Services.AddScoped<AdminAppInstallationService>();
builder.Services.AddScoped<AdminAppVisibilityService>();
builder.Services.AddScoped<AppVisibilityService>();
builder.Services.AddScoped<AppTokenService>();
builder.Services.AddScoped<AuditLogService>();
builder.Services.AddScoped<UserAppPreferenceService>();
builder.Services.AddScoped<UserAppService>();
builder.Services.AddScoped<WidgetLibraryService>();
builder.Services.AddScoped<PlatformInsightsService>();
builder.Services.AddScoped<WorkspaceService>();
builder.Services.AddScoped<TenantAdministrationService>();
builder.Services.AddScoped<OperationsService>();
builder.Services.AddSingleton<AppManifestValidator>();
builder.Services.AddSingleton(provider =>
{
    var options = PlatformAppTokenOptions.FromConfiguration(
        provider.GetRequiredService<IConfiguration>(),
        provider.GetRequiredService<IHostEnvironment>());
    var tokenLogger = provider.GetRequiredService<ILoggerFactory>().CreateLogger("AppTokens");

    if (provider.GetRequiredService<IHostEnvironment>().IsDevelopment() && !appTokenPrivateKeyConfigured)
    {
        tokenLogger.LogWarning("Using an ephemeral development app token signing key. Configure AppTokens:SigningKey for stable tokens.");
    }

    return options;
});
builder.Services.AddSingleton<IAppTokenIssuer>(provider =>
{
    var options = provider.GetRequiredService<PlatformAppTokenOptions>();
    return new JwtAppTokenIssuer(options.ToIssuerOptions());
});
builder.Services.AddHttpClient<IAppManifestLoader, HttpAppManifestLoader>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(10);
});

var app = builder.Build();
var serviceName = app.Configuration["Application:Name"] ?? "Platform.Api";
var logger = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger(serviceName);

logger.LogInformation(
    "Starting {ServiceName} in {EnvironmentName}",
    serviceName,
    app.Environment.EnvironmentName);

await app.MigrateAndSeedPlatformDevelopmentDataAsync();

app.UseCors(PlatformShellCorsPolicy);

app.MapGet("/health", (IHostEnvironment environment) =>
    Results.Ok(new HealthResponse(
        Status: "Healthy",
        Service: serviceName,
        Environment: environment.EnvironmentName)));

app.MapGet("/.well-known/jwks.json", (PlatformAppTokenOptions options) =>
    Results.Ok(RsaSecurityKeyFactory.CreatePublicJwks(options.SigningKey)));

app.MapGet("/me", async (
    ICurrentUserContextResolver currentUserContextResolver,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    var resolution = await currentUserContextResolver.ResolveAsync(httpContext, cancellationToken);
    if (resolution.Status == CurrentUserContextResolutionStatus.Success && resolution.UserContext is not null)
    {
        return Results.Ok(resolution.UserContext);
    }

    return resolution.ToProblemResult();
});

app.MapGet("/apps", async (
    UserAppService userAppService,
    ICurrentUserContextResolver currentUserContextResolver,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    var resolution = await currentUserContextResolver.ResolveAsync(httpContext, cancellationToken);
    if (resolution.Status != CurrentUserContextResolutionStatus.Success || resolution.UserContext is null)
    {
        return resolution.ToProblemResult();
    }

    var apps = await userAppService.ListAvailableAppsAsync(resolution.UserContext, cancellationToken);
    return Results.Ok(apps);
});

app.MapGet("/apps/available", async (
    UserAppService userAppService,
    ICurrentUserContextResolver currentUserContextResolver,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    var resolution = await currentUserContextResolver.ResolveAsync(httpContext, cancellationToken);
    if (resolution.Status != CurrentUserContextResolutionStatus.Success || resolution.UserContext is null)
    {
        return resolution.ToProblemResult();
    }

    var apps = await userAppService.ListAvailableAppsAsync(resolution.UserContext, cancellationToken);
    return Results.Ok(apps);
});

app.MapGet("/apps/library", async (
    UserAppService userAppService,
    ICurrentUserContextResolver currentUserContextResolver,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    var resolution = await currentUserContextResolver.ResolveAsync(httpContext, cancellationToken);
    if (resolution.Status != CurrentUserContextResolutionStatus.Success || resolution.UserContext is null)
    {
        return resolution.ToProblemResult();
    }

    var apps = await userAppService.ListLibraryAppsAsync(resolution.UserContext, cancellationToken);
    return Results.Ok(apps);
});

app.MapGet("/apps/shortcuts", async (
    UserAppService userAppService,
    ICurrentUserContextResolver currentUserContextResolver,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    var resolution = await currentUserContextResolver.ResolveAsync(httpContext, cancellationToken);
    if (resolution.Status != CurrentUserContextResolutionStatus.Success || resolution.UserContext is null)
    {
        return resolution.ToProblemResult();
    }

    var apps = await userAppService.ListShortcutAppsAsync(resolution.UserContext, cancellationToken);
    return Results.Ok(apps);
});

app.MapPost("/apps/{appId:guid}/token", async (
    Guid appId,
    AppTokenService appTokenService,
    ICurrentUserContextResolver currentUserContextResolver,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    var resolution = await currentUserContextResolver.ResolveAsync(httpContext, cancellationToken);
    if (resolution.Status != CurrentUserContextResolutionStatus.Success || resolution.UserContext is null)
    {
        return resolution.ToProblemResult();
    }

    var result = await appTokenService.IssueAsync(appId, resolution.UserContext, cancellationToken);

    return result.Status switch
    {
        AppTokenIssueResultStatus.Issued => Results.Ok(result.Token),
        AppTokenIssueResultStatus.AppNotFound => AppNotFoundProblem(appId),
        AppTokenIssueResultStatus.AppNotInstalledForUser => AppTokenUnavailableProblem(appId),
        _ => Results.Problem(statusCode: StatusCodes.Status500InternalServerError)
    };
});

app.MapPost("/apps/library/{appId:guid}", async (
    Guid appId,
    UserAppPreferenceService userAppPreferenceService,
    ICurrentUserContextResolver currentUserContextResolver,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    var resolution = await currentUserContextResolver.ResolveAsync(httpContext, cancellationToken);
    if (resolution.Status != CurrentUserContextResolutionStatus.Success || resolution.UserContext is null)
    {
        return resolution.ToProblemResult();
    }

    var result = await userAppPreferenceService.AddAsync(appId, resolution.UserContext, cancellationToken);

    return result.Status switch
    {
        UserAppPreferenceResultStatus.Updated => Results.Ok(result.Preference),
        UserAppPreferenceResultStatus.AppNotFound => AppNotFoundProblem(appId),
        UserAppPreferenceResultStatus.AppNotVisible => AppNotVisibleProblem(appId),
        _ => Results.Problem(statusCode: StatusCodes.Status500InternalServerError)
    };
});

app.MapPost("/apps/shortcuts/{appId:guid}", async (
    Guid appId,
    UserAppPreferenceService userAppPreferenceService,
    ICurrentUserContextResolver currentUserContextResolver,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    var resolution = await currentUserContextResolver.ResolveAsync(httpContext, cancellationToken);
    if (resolution.Status != CurrentUserContextResolutionStatus.Success || resolution.UserContext is null)
    {
        return resolution.ToProblemResult();
    }

    var result = await userAppPreferenceService.AddShortcutAsync(appId, resolution.UserContext, cancellationToken);

    return result.Status switch
    {
        UserAppPreferenceResultStatus.Updated => Results.Ok(result.Preference),
        UserAppPreferenceResultStatus.AppNotFound => AppNotFoundProblem(appId),
        UserAppPreferenceResultStatus.AppNotVisible => AppNotVisibleProblem(appId),
        UserAppPreferenceResultStatus.AppNotInLibrary => AppNotInLibraryProblem(appId),
        _ => Results.Problem(statusCode: StatusCodes.Status500InternalServerError)
    };
});

app.MapDelete("/apps/shortcuts/{appId:guid}", async (
    Guid appId,
    UserAppPreferenceService userAppPreferenceService,
    ICurrentUserContextResolver currentUserContextResolver,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    var resolution = await currentUserContextResolver.ResolveAsync(httpContext, cancellationToken);
    if (resolution.Status != CurrentUserContextResolutionStatus.Success || resolution.UserContext is null)
    {
        return resolution.ToProblemResult();
    }

    var result = await userAppPreferenceService.RemoveShortcutAsync(appId, resolution.UserContext, cancellationToken);

    return result.Status switch
    {
        UserAppPreferenceResultStatus.Updated => Results.Ok(result.Preference),
        UserAppPreferenceResultStatus.AppNotFound => AppNotFoundProblem(appId),
        UserAppPreferenceResultStatus.AppNotVisible => AppNotVisibleProblem(appId),
        UserAppPreferenceResultStatus.AppNotInLibrary => AppNotInLibraryProblem(appId),
        _ => Results.Problem(statusCode: StatusCodes.Status500InternalServerError)
    };
});

app.MapPut("/apps/shortcuts/order", async (
    UpdateAppShortcutOrderRequest request,
    UserAppPreferenceService userAppPreferenceService,
    ICurrentUserContextResolver currentUserContextResolver,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    var resolution = await currentUserContextResolver.ResolveAsync(httpContext, cancellationToken);
    if (resolution.Status != CurrentUserContextResolutionStatus.Success || resolution.UserContext is null)
    {
        return resolution.ToProblemResult();
    }

    var result = await userAppPreferenceService.UpdateShortcutOrderAsync(
        request.AppIds,
        resolution.UserContext,
        cancellationToken);

    return result.Status switch
    {
        UserAppShortcutOrderResultStatus.Updated => Results.NoContent(),
        UserAppShortcutOrderResultStatus.Invalid => Results.ValidationProblem(result.Errors ?? new Dictionary<string, string[]>()),
        _ => Results.Problem(statusCode: StatusCodes.Status500InternalServerError)
    };
});

app.MapPost("/apps/{appId:guid}/my-app", async (
    Guid appId,
    UserAppPreferenceService userAppPreferenceService,
    ICurrentUserContextResolver currentUserContextResolver,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    var resolution = await currentUserContextResolver.ResolveAsync(httpContext, cancellationToken);
    if (resolution.Status != CurrentUserContextResolutionStatus.Success || resolution.UserContext is null)
    {
        return resolution.ToProblemResult();
    }

    var result = await userAppPreferenceService.AddAsync(appId, resolution.UserContext, cancellationToken);

    return result.Status switch
    {
        UserAppPreferenceResultStatus.Updated => Results.Ok(result.Preference),
        UserAppPreferenceResultStatus.AppNotFound => AppNotFoundProblem(appId),
        UserAppPreferenceResultStatus.AppNotVisible => AppNotVisibleProblem(appId),
        _ => Results.Problem(statusCode: StatusCodes.Status500InternalServerError)
    };
});

app.MapDelete("/apps/library/{appId:guid}", async (
    Guid appId,
    UserAppPreferenceService userAppPreferenceService,
    ICurrentUserContextResolver currentUserContextResolver,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    var resolution = await currentUserContextResolver.ResolveAsync(httpContext, cancellationToken);
    if (resolution.Status != CurrentUserContextResolutionStatus.Success || resolution.UserContext is null)
    {
        return resolution.ToProblemResult();
    }

    var result = await userAppPreferenceService.RemoveAsync(appId, resolution.UserContext, cancellationToken);

    return result.Status switch
    {
        UserAppPreferenceResultStatus.Updated => Results.Ok(result.Preference),
        UserAppPreferenceResultStatus.AppNotFound => AppNotFoundProblem(appId),
        UserAppPreferenceResultStatus.AppNotVisible => AppNotVisibleProblem(appId),
        _ => Results.Problem(statusCode: StatusCodes.Status500InternalServerError)
    };
});

app.MapDelete("/apps/{appId:guid}/my-app", async (
    Guid appId,
    UserAppPreferenceService userAppPreferenceService,
    ICurrentUserContextResolver currentUserContextResolver,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    var resolution = await currentUserContextResolver.ResolveAsync(httpContext, cancellationToken);
    if (resolution.Status != CurrentUserContextResolutionStatus.Success || resolution.UserContext is null)
    {
        return resolution.ToProblemResult();
    }

    var result = await userAppPreferenceService.RemoveAsync(appId, resolution.UserContext, cancellationToken);

    return result.Status switch
    {
        UserAppPreferenceResultStatus.Updated => Results.Ok(result.Preference),
        UserAppPreferenceResultStatus.AppNotFound => AppNotFoundProblem(appId),
        UserAppPreferenceResultStatus.AppNotVisible => AppNotVisibleProblem(appId),
        _ => Results.Problem(statusCode: StatusCodes.Status500InternalServerError)
    };
});

app.MapGet("/admin/authorization-check", async (
    ICurrentUserContextResolver currentUserContextResolver,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    var resolution = await currentUserContextResolver.ResolveAsync(httpContext, cancellationToken);
    if (resolution.Status != CurrentUserContextResolutionStatus.Success || resolution.UserContext is null)
    {
        return resolution.ToProblemResult();
    }

    if (!resolution.UserContext.IsInRole(PlatformRoles.Admin))
    {
        return PlatformAuthorization.AdminRoleRequiredProblem();
    }

    return Results.Ok(new AdminAuthorizationCheckResponse(
        Status: "Authorized",
        UserId: resolution.UserContext.UserId,
        Email: resolution.UserContext.Email,
        Roles: resolution.UserContext.Roles));
});

app.MapGet("/admin/apps", async (
    AdminAppCatalogService appCatalogService,
    ICurrentUserContextResolver currentUserContextResolver,
    HttpContext httpContext,
    Guid? businessUnitId,
    CancellationToken cancellationToken) =>
{
    var authorizationResult = await RequireAdminAsync(
        currentUserContextResolver,
        httpContext,
        cancellationToken);
    if (authorizationResult is not null)
    {
        return authorizationResult;
    }

    var apps = await appCatalogService.ListAppsAsync(businessUnitId, cancellationToken);
    if (apps is null)
    {
        return BusinessUnitNotFoundProblem(businessUnitId!.Value);
    }

    return Results.Ok(apps);
});

app.MapGet("/admin/apps/{appId:guid}", async (
    Guid appId,
    AdminAppCatalogService appCatalogService,
    ICurrentUserContextResolver currentUserContextResolver,
    HttpContext httpContext,
    Guid? businessUnitId,
    CancellationToken cancellationToken) =>
{
    var authorizationResult = await RequireAdminAsync(
        currentUserContextResolver,
        httpContext,
        cancellationToken);
    if (authorizationResult is not null)
    {
        return authorizationResult;
    }

    var lookupResult = await appCatalogService.GetAppAsync(appId, businessUnitId, cancellationToken);
    return lookupResult.Status switch
    {
        AppCatalogItemLookupStatus.Found => Results.Ok(lookupResult.App),
        AppCatalogItemLookupStatus.BusinessUnitNotFound => BusinessUnitNotFoundProblem(businessUnitId!.Value),
        AppCatalogItemLookupStatus.AppNotFound => AppNotFoundProblem(appId),
        _ => Results.Problem(statusCode: StatusCodes.Status500InternalServerError)
    };
});

app.MapPost("/admin/app-installations", async (
    CreateAppInstallationRequest request,
    AdminAppInstallationService appInstallationService,
    ICurrentUserContextResolver currentUserContextResolver,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    if (request.AppId == Guid.Empty || request.BusinessUnitId == Guid.Empty)
    {
        return AppInstallationRequestProblem(request);
    }

    var resolution = await currentUserContextResolver.ResolveAsync(httpContext, cancellationToken);
    if (resolution.Status != CurrentUserContextResolutionStatus.Success || resolution.UserContext is null)
    {
        return resolution.ToProblemResult();
    }

    if (!resolution.UserContext.IsInRole(PlatformRoles.Admin))
    {
        return PlatformAuthorization.AdminRoleRequiredProblem();
    }

    var result = await appInstallationService.InstallAsync(
        request,
        resolution.UserContext,
        cancellationToken);

    return result.Status switch
    {
        AppInstallationResultStatus.Installed => Results.Created(
            $"/admin/app-installations/{result.Installation!.Id}",
            result.Installation),
        AppInstallationResultStatus.AlreadyInstalled => Results.Ok(result.Installation),
        AppInstallationResultStatus.AppNotFound => AppNotFoundProblem(request.AppId),
        AppInstallationResultStatus.BusinessUnitNotFound => BusinessUnitNotFoundProblem(request.BusinessUnitId),
        AppInstallationResultStatus.ManifestLoadFailed => ManifestLoadProblem(result.Error),
        AppInstallationResultStatus.ManifestInvalid => ManifestInvalidProblem(result.ValidationErrors),
        _ => Results.Problem(statusCode: StatusCodes.Status500InternalServerError)
    };
});

app.MapPut("/admin/app-installations/{installationId:guid}/visibility-scopes", async (
    Guid installationId,
    UpdateAppVisibilityScopesRequest request,
    AdminAppVisibilityService appVisibilityService,
    ICurrentUserContextResolver currentUserContextResolver,
    HttpContext httpContext,
    CancellationToken cancellationToken) =>
{
    var authorizationResult = await RequireAdminAsync(
        currentUserContextResolver,
        httpContext,
        cancellationToken);
    if (authorizationResult is not null)
    {
        return authorizationResult;
    }

    var result = await appVisibilityService.UpdateAsync(installationId, request, cancellationToken);
    return result.Status switch
    {
        AppVisibilityScopeUpdateResultStatus.Updated => Results.Ok(result.Response),
        AppVisibilityScopeUpdateResultStatus.InstallationNotFound => AppInstallationNotFoundProblem(installationId),
        AppVisibilityScopeUpdateResultStatus.Invalid => Results.ValidationProblem(result.Errors ?? new Dictionary<string, string[]>()),
        _ => Results.Problem(statusCode: StatusCodes.Status500InternalServerError)
    };
});

app.MapGet("/admin/audit-logs", async (
    AuditLogService auditLogService,
    ICurrentUserContextResolver currentUserContextResolver,
    HttpContext httpContext,
    int? limit,
    CancellationToken cancellationToken) =>
{
    var authorizationResult = await RequireAdminAsync(
        currentUserContextResolver,
        httpContext,
        cancellationToken);
    if (authorizationResult is not null)
    {
        return authorizationResult;
    }

    var auditLogs = await auditLogService.ListRecentAsync(limit ?? 100, cancellationToken);
    return Results.Ok(auditLogs);
});

app.MapWidgetLibraryEndpoints();
app.MapWorkspaceEndpoints();
app.MapTenantEndpoints();
app.MapOperationsEndpoints();

app.Run();

static async Task<IResult?> RequireAdminAsync(
    ICurrentUserContextResolver currentUserContextResolver,
    HttpContext httpContext,
    CancellationToken cancellationToken)
{
    var resolution = await currentUserContextResolver.ResolveAsync(httpContext, cancellationToken);
    if (resolution.Status != CurrentUserContextResolutionStatus.Success || resolution.UserContext is null)
    {
        return resolution.ToProblemResult();
    }

    return resolution.UserContext.IsInRole(PlatformRoles.Admin)
        ? null
        : PlatformAuthorization.AdminRoleRequiredProblem();
}

static IResult BusinessUnitNotFoundProblem(Guid businessUnitId) =>
    Results.Problem(
        title: "Business unit was not found.",
        detail: $"No business unit exists with ID '{businessUnitId}'.",
        statusCode: StatusCodes.Status404NotFound);

static IResult AppNotFoundProblem(Guid appId) =>
    Results.Problem(
        title: "App catalog item was not found.",
        detail: $"No app catalog item exists with ID '{appId}'.",
        statusCode: StatusCodes.Status404NotFound);

static IResult AppTokenUnavailableProblem(Guid appId) =>
    Results.Problem(
        title: "App token cannot be issued.",
        detail: $"App '{appId}' is not installed or visible to the current user.",
        statusCode: StatusCodes.Status403Forbidden);

static IResult AppNotVisibleProblem(Guid appId) =>
    Results.Problem(
        title: "App is not visible to the current user.",
        detail: $"App '{appId}' is not available to the current user's business units, roles, or teams.",
        statusCode: StatusCodes.Status403Forbidden);

static IResult AppNotInLibraryProblem(Guid appId) =>
    Results.Problem(
        title: "App is not in the current user's App Library.",
        detail: $"App '{appId}' must be added to App Library before it can be added to App Shortcuts.",
        statusCode: StatusCodes.Status409Conflict);

static IResult AppInstallationNotFoundProblem(Guid installationId) =>
    Results.Problem(
        title: "App installation was not found.",
        detail: $"No app installation exists with ID '{installationId}'.",
        statusCode: StatusCodes.Status404NotFound);

static IResult AppInstallationRequestProblem(CreateAppInstallationRequest request)
{
    var errors = new Dictionary<string, string[]>();
    if (request.AppId == Guid.Empty)
    {
        errors["appId"] = ["appId must be a non-empty UUID."];
    }

    if (request.BusinessUnitId == Guid.Empty)
    {
        errors["businessUnitId"] = ["businessUnitId must be a non-empty UUID."];
    }

    return Results.ValidationProblem(errors);
}

static IResult ManifestLoadProblem(string? error) =>
    Results.Problem(
        title: "App manifest could not be loaded.",
        detail: error ?? "The app manifest could not be loaded from the catalog manifest URL.",
        statusCode: StatusCodes.Status502BadGateway);

static IResult ManifestInvalidProblem(IReadOnlyCollection<AppManifestValidationError>? errors) =>
    Results.Problem(
        title: "App manifest is invalid.",
        detail: "The app manifest failed validation and was not installed.",
        statusCode: StatusCodes.Status422UnprocessableEntity,
        extensions: new Dictionary<string, object?>
        {
            ["errors"] = errors?.Select(error => new
            {
                error.Field,
                error.Message
            }).ToArray() ?? []
        });

internal sealed record HealthResponse(string Status, string Service, string Environment);

internal sealed record AdminAuthorizationCheckResponse(
    string Status,
    Guid UserId,
    string Email,
    IReadOnlyCollection<string> Roles);

internal sealed record UpdateAppShortcutOrderRequest(IReadOnlyCollection<Guid> AppIds);
