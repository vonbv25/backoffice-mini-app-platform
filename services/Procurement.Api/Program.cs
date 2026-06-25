using Microsoft.EntityFrameworkCore;
using Procurement.Api.Authentication;
using Procurement.Api.Data;
using Procurement.Api.Manifests;
using Procurement.Api.PurchaseRequests;
using Procurement.Api.Widgets;

const string ProcurementWebCorsPolicy = "ProcurementWeb";

var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole(options =>
{
    options.IncludeScopes = true;
});

builder.Services.AddCors(options =>
{
    var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];

    options.AddPolicy(ProcurementWebCorsPolicy, policy =>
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
builder.Services.Configure<ProcurementAppTokenOptions>(
    builder.Configuration.GetSection(ProcurementAppTokenOptions.SectionName));
builder.Services.AddHttpClient<ProcurementAppTokenValidator>();
var databaseProvider = builder.Configuration["Database:Provider"];
var useInMemoryDatabase = string.Equals(databaseProvider, "InMemory", StringComparison.OrdinalIgnoreCase);
var useSqliteDatabase = string.Equals(databaseProvider, "Sqlite", StringComparison.OrdinalIgnoreCase);
var procurementConnectionString = useInMemoryDatabase
    ? null
    : builder.Configuration.GetConnectionString("Procurement")
        ?? throw new InvalidOperationException("Connection string 'Procurement' is not configured.");
builder.Services.AddDbContext<ProcurementDbContext>(options =>
{
    if (useInMemoryDatabase)
    {
        options.UseInMemoryDatabase("ProcurementPoc");
        return;
    }

    if (useSqliteDatabase)
    {
        options.UseSqlite(procurementConnectionString);
        return;
    }

    options.UseNpgsql(procurementConnectionString);
});
builder.Services.AddScoped<PurchaseRequestService>();
builder.Services.AddScoped<ProcurementWidgetDataService>();

var app = builder.Build();
var serviceName = app.Configuration["Application:Name"] ?? "Procurement.Api";
var logger = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger(serviceName);

logger.LogInformation(
    "Starting {ServiceName} in {EnvironmentName}",
    serviceName,
    app.Environment.EnvironmentName);

await app.MigrateProcurementDatabaseAsync();

app.UseCors(ProcurementWebCorsPolicy);

app.MapGet("/health", (IHostEnvironment environment) =>
    Results.Ok(new HealthResponse(
        Status: "Healthy",
        Service: serviceName,
        Environment: environment.EnvironmentName)));

app.MapGet("/.well-known/miniapp-manifest.json", (IConfiguration configuration) =>
    Results.Ok(ProcurementMiniAppManifest.Create(configuration)));

app.MapGet("/app-token-test", AppTokenTestEndpoint.HandleAsync);
app.MapPurchaseRequestEndpoints();
app.MapProcurementWidgetDataEndpoints();

app.Run();

internal sealed record HealthResponse(string Status, string Service, string Environment);
