using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace DocumentTracking.Api.Data;

public sealed class DocumentTrackingDbContextFactory : IDesignTimeDbContextFactory<DocumentTrackingDbContext>
{
    public DocumentTrackingDbContext CreateDbContext(string[] args)
    {
        var environmentName = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Development";
        var configuration = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: false)
            .AddJsonFile($"appsettings.{environmentName}.json", optional: true)
            .AddEnvironmentVariables()
            .Build();

        var connectionString = configuration.GetConnectionString("DocumentTracking")
            ?? throw new InvalidOperationException("Connection string 'DocumentTracking' is not configured.");

        var optionsBuilder = new DbContextOptionsBuilder<DocumentTrackingDbContext>();
        optionsBuilder.UseNpgsql(connectionString);

        return new DocumentTrackingDbContext(optionsBuilder.Options);
    }
}
