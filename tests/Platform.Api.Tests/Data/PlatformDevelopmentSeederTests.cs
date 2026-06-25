using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Platform.Api.AppCatalog;
using Platform.Api.Data;
using Platform.Api.Widgets;

namespace Platform.Api.Tests.Data;

public sealed class PlatformDevelopmentSeederTests
{
    [Fact]
    public async Task Local_seed_includes_document_tracking_and_graph_widgets()
    {
        await using var dbContext = CreateDbContext();

        await InvokeSeedAsync(dbContext);

        var documentTrackingApp = await dbContext.AppCatalogItems.SingleAsync(app => app.Slug == "document-tracking");
        Assert.Equal("documentTracking", documentTrackingApp.ModuleScope);
        Assert.Equal("./DocumentTrackingApp", documentTrackingApp.ExposedModule);

        var documentInstallation = await dbContext.AppInstallations.SingleAsync(installation =>
            installation.AppCatalogItemId == documentTrackingApp.Id);
        Assert.Equal(AppInstallationStatuses.Installed, documentInstallation.Status);

        var documentPermissions = await dbContext.AppPermissions
            .Where(permission => permission.AppCatalogItemId == documentTrackingApp.Id)
            .Select(permission => permission.PermissionKey)
            .ToArrayAsync();
        Assert.Contains("document_tracking.view", documentPermissions);
        Assert.Contains("document_tracking.create_document", documentPermissions);
        Assert.Contains("document_tracking.update_document", documentPermissions);

        var widgetKeys = await dbContext.Widgets
            .Where(widget => widget.AppCatalogItemId == documentTrackingApp.Id || widget.AppCatalogItem!.Slug == "procurement")
            .Select(widget => widget.WidgetKey)
            .ToArrayAsync();
        Assert.Contains("document-status-summary", widgetKeys);
        Assert.Contains("document-aging", widgetKeys);
        Assert.Contains("procurement-request-status", widgetKeys);
        Assert.Contains("procurement-spend-trend", widgetKeys);

        Assert.Empty(await dbContext.UserAppPreferences.ToArrayAsync());

        var documentWidget = await dbContext.Widgets
            .Include(widget => widget.Dependencies)
            .SingleAsync(widget => widget.WidgetKey == "document-status-summary");
        Assert.Equal(WidgetStatuses.Active, documentWidget.Status);
        Assert.Equal("document-tracking", Assert.Single(documentWidget.Dependencies).RequiredAppKey);

        Assert.Contains(await dbContext.OrganizationUnits.Select(unit => unit.Code).ToArrayAsync(), code => code == "MNL");

        var workflow = await dbContext.WorkflowDefinitions.SingleAsync(item =>
            item.WorkflowKey == "document-maker-checker");
        Assert.Equal("document-tracking", workflow.ModuleKey);
        Assert.True(workflow.IsEnabled);

        var openTask = await dbContext.WorkflowTasks
            .Include(task => task.WorkflowInstance)
            .SingleAsync(task => task.Title.Contains("Checker approval"));
        Assert.Equal("pending", openTask.Status);
        Assert.Equal("DOC-2026-0007", openTask.WorkflowInstance?.SubjectId);

        var evidence = await dbContext.EvidenceItems
            .Include(item => item.Attachments)
            .SingleAsync(item => item.SubjectId == "DOC-2026-0007");
        Assert.Equal("approval-evidence", evidence.EvidenceType);
        Assert.Equal("branch-license-renewal.pdf", Assert.Single(evidence.Attachments).FileName);
    }

    private static PlatformDbContext CreateDbContext() =>
        new(new DbContextOptionsBuilder<PlatformDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    private static async Task InvokeSeedAsync(PlatformDbContext dbContext)
    {
        var method = typeof(PlatformDevelopmentSeeder).GetMethod(
            "SeedAsync",
            BindingFlags.NonPublic | BindingFlags.Static);
        Assert.NotNull(method);

        var task = Assert.IsAssignableFrom<Task>(method!.Invoke(
            null,
            [dbContext, NullLogger.Instance]));

        await task;
    }
}
