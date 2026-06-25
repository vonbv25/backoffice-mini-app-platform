using DocumentTracking.Api.Authentication;
using DocumentTracking.Api.Data;
using DocumentTracking.Api.Documents;
using DocumentTracking.Api.Manifests;
using DocumentTracking.Api.Widgets;
using Microsoft.EntityFrameworkCore;

const string DocumentTrackingWebCorsPolicy = "DocumentTrackingWeb";

var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole(options =>
{
    options.IncludeScopes = true;
});

builder.Services.AddCors(options =>
{
    var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];

    options.AddPolicy(DocumentTrackingWebCorsPolicy, policy =>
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
builder.Services.Configure<DocumentTrackingAppTokenOptions>(
    builder.Configuration.GetSection(DocumentTrackingAppTokenOptions.SectionName));
builder.Services.AddHttpClient<DocumentTrackingAppTokenValidator>();
var databaseProvider = builder.Configuration["Database:Provider"];
var useInMemoryDatabase = string.Equals(databaseProvider, "InMemory", StringComparison.OrdinalIgnoreCase);
var useSqliteDatabase = string.Equals(databaseProvider, "Sqlite", StringComparison.OrdinalIgnoreCase);
var documentTrackingConnectionString = useInMemoryDatabase
    ? null
    : builder.Configuration.GetConnectionString("DocumentTracking")
        ?? throw new InvalidOperationException("Connection string 'DocumentTracking' is not configured.");
builder.Services.AddDbContext<DocumentTrackingDbContext>(options =>
{
    if (useInMemoryDatabase)
    {
        options.UseInMemoryDatabase("DocumentTrackingPoc");
        return;
    }

    if (useSqliteDatabase)
    {
        options.UseSqlite(documentTrackingConnectionString);
        return;
    }

    options.UseNpgsql(documentTrackingConnectionString);
});
builder.Services.AddScoped<DocumentService>();
builder.Services.AddScoped<DocumentWidgetDataService>();

var app = builder.Build();
var serviceName = app.Configuration["Application:Name"] ?? "DocumentTracking.Api";
var logger = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger(serviceName);

logger.LogInformation(
    "Starting {ServiceName} in {EnvironmentName}",
    serviceName,
    app.Environment.EnvironmentName);

await app.MigrateDocumentTrackingDatabaseAsync();

app.UseCors(DocumentTrackingWebCorsPolicy);

app.MapGet("/health", (IHostEnvironment environment) =>
    Results.Ok(new HealthResponse(
        Status: "Healthy",
        Service: serviceName,
        Environment: environment.EnvironmentName)));

app.MapGet("/.well-known/miniapp-manifest.json", (IConfiguration configuration) =>
    Results.Ok(DocumentTrackingMiniAppManifest.Create(configuration)));

app.MapGet("/app-token-test", AppTokenTestEndpoint.HandleAsync);
app.MapDocumentEndpoints();
app.MapDocumentWidgetDataEndpoints();

app.Run();

internal sealed record HealthResponse(string Status, string Service, string Environment);
