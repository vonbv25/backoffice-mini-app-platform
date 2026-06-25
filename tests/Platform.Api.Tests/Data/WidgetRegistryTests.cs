using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Platform.Api.Data;
using Platform.Api.Entities;

namespace Platform.Api.Tests.Data;

public sealed class WidgetRegistryTests
{
    private static readonly Guid AppId = Guid.Parse("07000000-0000-0000-0000-000000000001");

    [Fact]
    public void Widget_model_uses_micro_frontend_module_metadata_mapping()
    {
        using var dbContext = CreateRelationalDbContext();
        var entity = dbContext.Model.FindEntityType(typeof(Widget));
        Assert.NotNull(entity);
        var table = StoreObjectIdentifier.Table("widgets", null);

        Assert.Equal("widgets", entity!.GetTableName());
        Assert.Equal("app_id", entity.FindProperty(nameof(Widget.AppCatalogItemId))!.GetColumnName(table));
        Assert.Equal("remote_entry_url", entity.FindProperty(nameof(Widget.RemoteEntryUrl))!.GetColumnName(table));
        Assert.Equal("module_scope", entity.FindProperty(nameof(Widget.ModuleScope))!.GetColumnName(table));
        Assert.Equal("exposed_module", entity.FindProperty(nameof(Widget.ExposedModule))!.GetColumnName(table));
        Assert.Equal("jsonb", entity.FindProperty(nameof(Widget.ConfigSchema))!.GetColumnType());

        Assert.Contains(entity.GetIndexes(), index =>
            index.IsUnique
            && index.GetDatabaseName() == "ix_widgets_app_id_widget_key"
            && index.Properties.Select(property => property.Name).SequenceEqual(
            [
                nameof(Widget.AppCatalogItemId),
                nameof(Widget.WidgetKey)
            ]));

        var dependencyEntity = dbContext.Model.FindEntityType(typeof(WidgetAppDependency));
        Assert.NotNull(dependencyEntity);
        var dependencyTable = StoreObjectIdentifier.Table("widget_app_dependencies", null);

        Assert.Equal("widget_app_dependencies", dependencyEntity!.GetTableName());
        Assert.Equal("widget_id", dependencyEntity.FindProperty(nameof(WidgetAppDependency.WidgetId))!.GetColumnName(dependencyTable));
        Assert.Equal("required_app_key", dependencyEntity.FindProperty(nameof(WidgetAppDependency.RequiredAppKey))!.GetColumnName(dependencyTable));
        Assert.Contains(dependencyEntity.GetIndexes(), index =>
            index.IsUnique
            && index.GetDatabaseName() == "ix_widget_app_dependencies_widget_id_required_app_key"
            && index.Properties.Select(property => property.Name).SequenceEqual(
            [
                nameof(WidgetAppDependency.WidgetId),
                nameof(WidgetAppDependency.RequiredAppKey)
            ]));
    }

    [Fact]
    public async Task Widgets_can_be_stored_and_queried_through_platform_db_context()
    {
        await using var dbContext = CreateDbContext();
        dbContext.AppCatalogItems.Add(ProcurementApp());
        var widgetId = Guid.Parse("09000000-0000-0000-0000-000000000001");
        dbContext.Widgets.Add(new Widget
        {
            Id = widgetId,
            AppCatalogItemId = AppId,
            WidgetKey = "pending-approvals",
            Name = "Pending approvals",
            Description = "Purchase requests waiting for approval.",
            RemoteEntryUrl = "http://127.0.0.1:5174/remoteEntry.js",
            ModuleScope = "procurement",
            ExposedModule = "./widgets/PendingApprovals",
            DefaultWidth = 4,
            DefaultHeight = 3,
            ConfigSchema = "{}",
            RequiredPermission = "procurement.approve_request",
            Status = "active"
        });
        dbContext.WidgetAppDependencies.Add(new WidgetAppDependency
        {
            Id = Guid.Parse("09000000-0000-0000-0000-000000000101"),
            WidgetId = widgetId,
            RequiredAppKey = "procurement"
        });
        await dbContext.SaveChangesAsync();

        var widget = await dbContext.Widgets
            .Include(item => item.AppCatalogItem)
            .Include(item => item.Dependencies)
            .SingleAsync(item => item.WidgetKey == "pending-approvals");

        Assert.Equal("http://127.0.0.1:5174/remoteEntry.js", widget.RemoteEntryUrl);
        Assert.Equal("procurement", widget.ModuleScope);
        Assert.Equal("./widgets/PendingApprovals", widget.ExposedModule);
        Assert.Equal("procurement.approve_request", widget.RequiredPermission);
        Assert.Equal("Procurement", widget.AppCatalogItem!.Name);
        Assert.Equal("procurement", Assert.Single(widget.Dependencies).RequiredAppKey);
    }

    private static PlatformDbContext CreateDbContext() =>
        new(new DbContextOptionsBuilder<PlatformDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    private static PlatformDbContext CreateRelationalDbContext() =>
        new(new DbContextOptionsBuilder<PlatformDbContext>()
            .UseNpgsql("Host=localhost;Database=platform_tests;Username=platform;Password=platform_dev_password")
            .Options);

    private static AppCatalogItem ProcurementApp() =>
        new()
        {
            Id = AppId,
            Slug = "procurement",
            Name = "Procurement",
            Description = "Manage purchase requests.",
            Publisher = "Backoffice Platform",
            Category = "Operations",
            Version = "1.0.0",
            ManifestUrl = "http://localhost:54319/.well-known/miniapp-manifest.json",
            RemoteEntryUrl = "http://127.0.0.1:5174/remoteEntry.js",
            ModuleScope = "procurement",
            ExposedModule = "./App",
            IsEnabled = true
        };
}
