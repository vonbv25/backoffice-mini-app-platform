using Microsoft.EntityFrameworkCore;
using Platform.Api.Entities;

namespace Platform.Api.Data;

public sealed class PlatformDbContext(DbContextOptions<PlatformDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();

    public DbSet<BusinessUnit> BusinessUnits => Set<BusinessUnit>();

    public DbSet<Team> Teams => Set<Team>();

    public DbSet<TeamMember> TeamMembers => Set<TeamMember>();

    public DbSet<Role> Roles => Set<Role>();

    public DbSet<UserRole> UserRoles => Set<UserRole>();

    public DbSet<AppCatalogItem> AppCatalogItems => Set<AppCatalogItem>();

    public DbSet<AppInstallation> AppInstallations => Set<AppInstallation>();

    public DbSet<AppVisibilityScope> AppVisibilityScopes => Set<AppVisibilityScope>();

    public DbSet<AppPermission> AppPermissions => Set<AppPermission>();

    public DbSet<UserAppPreference> UserAppPreferences => Set<UserAppPreference>();

    public DbSet<UserWorkspacePreference> UserWorkspacePreferences => Set<UserWorkspacePreference>();

    public DbSet<AppAllowedOrigin> AppAllowedOrigins => Set<AppAllowedOrigin>();

    public DbSet<Widget> Widgets => Set<Widget>();

    public DbSet<WidgetAppDependency> WidgetAppDependencies => Set<WidgetAppDependency>();

    public DbSet<Workspace> Workspaces => Set<Workspace>();

    public DbSet<WorkspaceWidget> WorkspaceWidgets => Set<WorkspaceWidget>();

    public DbSet<WorkspaceShare> WorkspaceShares => Set<WorkspaceShare>();

    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    public DbSet<TenantAdminAssignment> TenantAdminAssignments => Set<TenantAdminAssignment>();

    public DbSet<TenantBrandingSettings> TenantBrandingSettings => Set<TenantBrandingSettings>();

    public DbSet<TenantAnnouncement> TenantAnnouncements => Set<TenantAnnouncement>();

    public DbSet<TenantWidgetAvailability> TenantWidgetAvailabilities => Set<TenantWidgetAvailability>();

    public DbSet<OrganizationUnit> OrganizationUnits => Set<OrganizationUnit>();

    public DbSet<WorkflowDefinition> WorkflowDefinitions => Set<WorkflowDefinition>();

    public DbSet<WorkflowInstance> WorkflowInstances => Set<WorkflowInstance>();

    public DbSet<WorkflowTask> WorkflowTasks => Set<WorkflowTask>();

    public DbSet<ApprovalDecision> ApprovalDecisions => Set<ApprovalDecision>();

    public DbSet<EvidenceItem> EvidenceItems => Set<EvidenceItem>();

    public DbSet<AttachmentReference> AttachmentReferences => Set<AttachmentReference>();

    public DbSet<OperationalComment> OperationalComments => Set<OperationalComment>();

    public override int SaveChanges()
    {
        SetTimestamps();

        return base.SaveChanges();
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        SetTimestamps();

        return base.SaveChangesAsync(cancellationToken);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(entity =>
        {
            entity.ToTable("users");

            entity.HasKey(user => user.Id).HasName("pk_users");

            entity.Property(user => user.Id)
                .HasColumnName("id")
                .ValueGeneratedNever();

            entity.Property(user => user.Email)
                .HasColumnName("email")
                .HasMaxLength(320)
                .IsRequired();

            entity.Property(user => user.DisplayName)
                .HasColumnName("display_name")
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(user => user.IsAdmin)
                .HasColumnName("is_admin")
                .IsRequired();

            ConfigureTimestamps(entity);

            entity.HasIndex(user => user.Email)
                .IsUnique()
                .HasDatabaseName("ix_users_email");
        });

        modelBuilder.Entity<BusinessUnit>(entity =>
        {
            entity.ToTable("business_units");

            entity.HasKey(businessUnit => businessUnit.Id).HasName("pk_business_units");

            entity.Property(businessUnit => businessUnit.Id)
                .HasColumnName("id")
                .ValueGeneratedNever();

            entity.Property(businessUnit => businessUnit.Code)
                .HasColumnName("code")
                .HasMaxLength(64)
                .IsRequired();

            entity.Property(businessUnit => businessUnit.Name)
                .HasColumnName("name")
                .HasMaxLength(200)
                .IsRequired();

            ConfigureTimestamps(entity);

            entity.HasIndex(businessUnit => businessUnit.Code)
                .IsUnique()
                .HasDatabaseName("ix_business_units_code");
        });

        modelBuilder.Entity<Team>(entity =>
        {
            entity.ToTable("teams");

            entity.HasKey(team => team.Id).HasName("pk_teams");

            entity.Property(team => team.Id)
                .HasColumnName("id")
                .ValueGeneratedNever();

            entity.Property(team => team.BusinessUnitId)
                .HasColumnName("business_unit_id")
                .IsRequired();

            entity.Property(team => team.Name)
                .HasColumnName("name")
                .HasMaxLength(200)
                .IsRequired();

            ConfigureTimestamps(entity);

            entity.HasIndex(team => new { team.BusinessUnitId, team.Name })
                .IsUnique()
                .HasDatabaseName("ix_teams_business_unit_id_name");

            entity.HasOne(team => team.BusinessUnit)
                .WithMany(businessUnit => businessUnit.Teams)
                .HasForeignKey(team => team.BusinessUnitId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("fk_teams_business_units_business_unit_id");
        });

        modelBuilder.Entity<TeamMember>(entity =>
        {
            entity.ToTable("team_members");

            entity.HasKey(teamMember => teamMember.Id).HasName("pk_team_members");

            entity.Property(teamMember => teamMember.Id)
                .HasColumnName("id")
                .ValueGeneratedNever();

            entity.Property(teamMember => teamMember.TeamId)
                .HasColumnName("team_id")
                .IsRequired();

            entity.Property(teamMember => teamMember.UserId)
                .HasColumnName("user_id")
                .IsRequired();

            ConfigureTimestamps(entity);

            entity.HasIndex(teamMember => new { teamMember.TeamId, teamMember.UserId })
                .IsUnique()
                .HasDatabaseName("ix_team_members_team_id_user_id");

            entity.HasIndex(teamMember => teamMember.UserId)
                .HasDatabaseName("ix_team_members_user_id");

            entity.HasOne(teamMember => teamMember.Team)
                .WithMany(team => team.Members)
                .HasForeignKey(teamMember => teamMember.TeamId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("fk_team_members_teams_team_id");

            entity.HasOne(teamMember => teamMember.User)
                .WithMany(user => user.TeamMemberships)
                .HasForeignKey(teamMember => teamMember.UserId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("fk_team_members_users_user_id");
        });

        modelBuilder.Entity<Role>(entity =>
        {
            entity.ToTable("roles");

            entity.HasKey(role => role.Id).HasName("pk_roles");

            entity.Property(role => role.Id)
                .HasColumnName("id")
                .ValueGeneratedNever();

            entity.Property(role => role.Name)
                .HasColumnName("name")
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(role => role.Description)
                .HasColumnName("description")
                .HasMaxLength(500)
                .IsRequired();

            ConfigureTimestamps(entity);

            entity.HasIndex(role => role.Name)
                .IsUnique()
                .HasDatabaseName("ix_roles_name");
        });

        modelBuilder.Entity<UserRole>(entity =>
        {
            entity.ToTable("user_roles");

            entity.HasKey(userRole => userRole.Id).HasName("pk_user_roles");

            entity.Property(userRole => userRole.Id)
                .HasColumnName("id")
                .ValueGeneratedNever();

            entity.Property(userRole => userRole.UserId)
                .HasColumnName("user_id")
                .IsRequired();

            entity.Property(userRole => userRole.RoleId)
                .HasColumnName("role_id")
                .IsRequired();

            ConfigureTimestamps(entity);

            entity.HasIndex(userRole => new { userRole.UserId, userRole.RoleId })
                .IsUnique()
                .HasDatabaseName("ix_user_roles_user_id_role_id");

            entity.HasIndex(userRole => userRole.RoleId)
                .HasDatabaseName("ix_user_roles_role_id");

            entity.HasOne(userRole => userRole.User)
                .WithMany(user => user.UserRoles)
                .HasForeignKey(userRole => userRole.UserId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("fk_user_roles_users_user_id");

            entity.HasOne(userRole => userRole.Role)
                .WithMany(role => role.UserRoles)
                .HasForeignKey(userRole => userRole.RoleId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("fk_user_roles_roles_role_id");
        });

        modelBuilder.Entity<AppCatalogItem>(entity =>
        {
            entity.ToTable("app_catalog_items");

            entity.HasKey(app => app.Id).HasName("pk_app_catalog_items");

            entity.Property(app => app.Id)
                .HasColumnName("id")
                .ValueGeneratedNever();

            entity.Property(app => app.Slug)
                .HasColumnName("slug")
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(app => app.Name)
                .HasColumnName("name")
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(app => app.Description)
                .HasColumnName("description")
                .HasMaxLength(1000)
                .IsRequired();

            entity.Property(app => app.Publisher)
                .HasColumnName("publisher")
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(app => app.Category)
                .HasColumnName("category")
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(app => app.Version)
                .HasColumnName("version")
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(app => app.ManifestUrl)
                .HasColumnName("manifest_url")
                .HasMaxLength(1000)
                .IsRequired();

            entity.Property(app => app.RemoteEntryUrl)
                .HasColumnName("remote_entry_url")
                .HasMaxLength(1000)
                .IsRequired();

            entity.Property(app => app.ModuleScope)
                .HasColumnName("module_scope")
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(app => app.ExposedModule)
                .HasColumnName("exposed_module")
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(app => app.IsEnabled)
                .HasColumnName("is_enabled")
                .IsRequired();

            ConfigureTimestamps(entity);

            entity.HasIndex(app => app.Slug)
                .IsUnique()
                .HasDatabaseName("ix_app_catalog_items_slug");
        });

        modelBuilder.Entity<AppInstallation>(entity =>
        {
            entity.ToTable("app_installations");

            entity.HasKey(installation => installation.Id).HasName("pk_app_installations");

            entity.Property(installation => installation.Id)
                .HasColumnName("id")
                .ValueGeneratedNever();

            entity.Property(installation => installation.AppCatalogItemId)
                .HasColumnName("app_catalog_item_id")
                .IsRequired();

            entity.Property(installation => installation.BusinessUnitId)
                .HasColumnName("business_unit_id")
                .IsRequired();

            entity.Property(installation => installation.InstalledByUserId)
                .HasColumnName("installed_by_user_id")
                .IsRequired();

            entity.Property(installation => installation.AppKey)
                .HasColumnName("app_key")
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(installation => installation.AppName)
                .HasColumnName("app_name")
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(installation => installation.AppVersion)
                .HasColumnName("app_version")
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(installation => installation.LaunchUrl)
                .HasColumnName("launch_url")
                .HasMaxLength(1000)
                .IsRequired();

            entity.Property(installation => installation.Status)
                .HasColumnName("status")
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(installation => installation.InstalledAt)
                .HasColumnName("installed_at")
                .HasColumnType("timestamp with time zone")
                .IsRequired();

            ConfigureTimestamps(entity);

            entity.HasIndex(installation => new { installation.AppCatalogItemId, installation.BusinessUnitId })
                .IsUnique()
                .HasDatabaseName("ix_app_installations_app_catalog_item_id_business_unit_id");

            entity.HasIndex(installation => installation.BusinessUnitId)
                .HasDatabaseName("ix_app_installations_business_unit_id");

            entity.HasIndex(installation => installation.InstalledByUserId)
                .HasDatabaseName("ix_app_installations_installed_by_user_id");

            entity.HasOne(installation => installation.AppCatalogItem)
                .WithMany(app => app.Installations)
                .HasForeignKey(installation => installation.AppCatalogItemId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("fk_app_installations_app_catalog_items_app_catalog_item_id");

            entity.HasOne(installation => installation.BusinessUnit)
                .WithMany(businessUnit => businessUnit.AppInstallations)
                .HasForeignKey(installation => installation.BusinessUnitId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("fk_app_installations_business_units_business_unit_id");

            entity.HasOne(installation => installation.InstalledByUser)
                .WithMany(user => user.InstalledApps)
                .HasForeignKey(installation => installation.InstalledByUserId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("fk_app_installations_users_installed_by_user_id");
        });

        modelBuilder.Entity<AppVisibilityScope>(entity =>
        {
            entity.ToTable("app_visibility_scopes");

            entity.HasKey(scope => scope.Id).HasName("pk_app_visibility_scopes");

            entity.Property(scope => scope.Id)
                .HasColumnName("id")
                .ValueGeneratedNever();

            entity.Property(scope => scope.AppInstallationId)
                .HasColumnName("app_installation_id")
                .IsRequired();

            entity.Property(scope => scope.ScopeType)
                .HasColumnName("scope_type")
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(scope => scope.ScopeId)
                .HasColumnName("scope_id")
                .IsRequired();

            ConfigureTimestamps(entity);

            entity.HasIndex(scope => new { scope.AppInstallationId, scope.ScopeType, scope.ScopeId })
                .IsUnique()
                .HasDatabaseName("ix_app_visibility_scopes_app_installation_id_scope_type_scope_id");

            entity.HasIndex(scope => new { scope.ScopeType, scope.ScopeId })
                .HasDatabaseName("ix_app_visibility_scopes_scope_type_scope_id");

            entity.HasOne(scope => scope.AppInstallation)
                .WithMany(installation => installation.VisibilityScopes)
                .HasForeignKey(scope => scope.AppInstallationId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("fk_app_visibility_scopes_app_installations_app_installation_id");
        });

        modelBuilder.Entity<AppPermission>(entity =>
        {
            entity.ToTable("app_permissions");

            entity.HasKey(permission => permission.Id).HasName("pk_app_permissions");

            entity.Property(permission => permission.Id)
                .HasColumnName("id")
                .ValueGeneratedNever();

            entity.Property(permission => permission.AppCatalogItemId)
                .HasColumnName("app_catalog_item_id")
                .IsRequired();

            entity.Property(permission => permission.AppKey)
                .HasColumnName("app_key")
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(permission => permission.PermissionKey)
                .HasColumnName("permission_key")
                .HasMaxLength(200)
                .IsRequired();

            ConfigureTimestamps(entity);

            entity.HasIndex(permission => new { permission.AppCatalogItemId, permission.PermissionKey })
                .IsUnique()
                .HasDatabaseName("ix_app_permissions_app_catalog_item_id_permission_key");

            entity.HasOne(permission => permission.AppCatalogItem)
                .WithMany(app => app.Permissions)
                .HasForeignKey(permission => permission.AppCatalogItemId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("fk_app_permissions_app_catalog_items_app_catalog_item_id");
        });

        modelBuilder.Entity<UserAppPreference>(entity =>
        {
            entity.ToTable("user_app_preferences");

            entity.HasKey(preference => preference.Id).HasName("pk_user_app_preferences");

            entity.Property(preference => preference.Id)
                .HasColumnName("id")
                .ValueGeneratedNever();

            entity.Property(preference => preference.UserId)
                .HasColumnName("user_id")
                .IsRequired();

            entity.Property(preference => preference.AppCatalogItemId)
                .HasColumnName("app_catalog_item_id")
                .IsRequired();

            entity.Property(preference => preference.Status)
                .HasColumnName("status")
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(preference => preference.IsShortcut)
                .HasColumnName("is_shortcut")
                .HasDefaultValue(false)
                .IsRequired();

            entity.Property(preference => preference.ShortcutSortOrder)
                .HasColumnName("shortcut_sort_order");

            ConfigureTimestamps(entity);

            entity.HasIndex(preference => new { preference.UserId, preference.AppCatalogItemId })
                .IsUnique()
                .HasDatabaseName("ix_user_app_preferences_user_id_app_catalog_item_id");

            entity.HasIndex(preference => preference.AppCatalogItemId)
                .HasDatabaseName("ix_user_app_preferences_app_catalog_item_id");

            entity.HasIndex(preference => new { preference.UserId, preference.IsShortcut, preference.ShortcutSortOrder })
                .HasDatabaseName("ix_user_app_preferences_user_shortcut_order");

            entity.HasOne(preference => preference.User)
                .WithMany(user => user.AppPreferences)
                .HasForeignKey(preference => preference.UserId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("fk_user_app_preferences_users_user_id");

            entity.HasOne(preference => preference.AppCatalogItem)
                .WithMany(app => app.UserPreferences)
                .HasForeignKey(preference => preference.AppCatalogItemId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("fk_user_app_preferences_app_catalog_items_app_catalog_item_id");
        });

        modelBuilder.Entity<UserWorkspacePreference>(entity =>
        {
            entity.ToTable("user_workspace_preferences");

            entity.HasKey(preference => preference.Id).HasName("pk_user_workspace_preferences");

            entity.Property(preference => preference.Id)
                .HasColumnName("id")
                .ValueGeneratedNever();

            entity.Property(preference => preference.UserId)
                .HasColumnName("user_id")
                .IsRequired();

            entity.Property(preference => preference.HomeWorkspaceId)
                .HasColumnName("home_workspace_id");

            ConfigureTimestamps(entity);

            entity.HasIndex(preference => preference.UserId)
                .IsUnique()
                .HasDatabaseName("ix_user_workspace_preferences_user_id");

            entity.HasIndex(preference => preference.HomeWorkspaceId)
                .HasDatabaseName("ix_user_workspace_preferences_home_workspace_id");

            entity.HasOne(preference => preference.User)
                .WithMany(user => user.WorkspacePreferences)
                .HasForeignKey(preference => preference.UserId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("fk_user_workspace_preferences_users_user_id");

            entity.HasOne(preference => preference.HomeWorkspace)
                .WithMany()
                .HasForeignKey(preference => preference.HomeWorkspaceId)
                .OnDelete(DeleteBehavior.SetNull)
                .HasConstraintName("fk_user_workspace_preferences_workspaces_home_workspace_id");
        });

        modelBuilder.Entity<AppAllowedOrigin>(entity =>
        {
            entity.ToTable("app_allowed_origins");

            entity.HasKey(origin => origin.Id).HasName("pk_app_allowed_origins");

            entity.Property(origin => origin.Id)
                .HasColumnName("id")
                .ValueGeneratedNever();

            entity.Property(origin => origin.AppCatalogItemId)
                .HasColumnName("app_id")
                .IsRequired();

            entity.Property(origin => origin.Origin)
                .HasColumnName("origin")
                .HasMaxLength(1000)
                .IsRequired();

            ConfigureTimestamps(entity);

            entity.HasIndex(origin => new { origin.AppCatalogItemId, origin.Origin })
                .IsUnique()
                .HasDatabaseName("ix_app_allowed_origins_app_id_origin");

            entity.HasOne(origin => origin.AppCatalogItem)
                .WithMany(app => app.AllowedOrigins)
                .HasForeignKey(origin => origin.AppCatalogItemId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("fk_app_allowed_origins_app_catalog_items_app_id");
        });

        modelBuilder.Entity<Widget>(entity =>
        {
            entity.ToTable("widgets");

            entity.HasKey(widget => widget.Id).HasName("pk_widgets");

            entity.Property(widget => widget.Id)
                .HasColumnName("id")
                .ValueGeneratedNever();

            entity.Property(widget => widget.AppCatalogItemId)
                .HasColumnName("app_id")
                .IsRequired();

            entity.Property(widget => widget.WidgetKey)
                .HasColumnName("widget_key")
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(widget => widget.Name)
                .HasColumnName("name")
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(widget => widget.Description)
                .HasColumnName("description")
                .HasMaxLength(1000)
                .IsRequired();

            entity.Property(widget => widget.RemoteEntryUrl)
                .HasColumnName("remote_entry_url")
                .HasMaxLength(1000)
                .IsRequired();

            entity.Property(widget => widget.ModuleScope)
                .HasColumnName("module_scope")
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(widget => widget.ExposedModule)
                .HasColumnName("exposed_module")
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(widget => widget.DefaultWidth)
                .HasColumnName("default_width")
                .IsRequired();

            entity.Property(widget => widget.DefaultHeight)
                .HasColumnName("default_height")
                .IsRequired();

            entity.Property(widget => widget.ConfigSchema)
                .HasColumnName("config_schema")
                .HasColumnType("jsonb")
                .IsRequired();

            entity.Property(widget => widget.RequiredPermission)
                .HasColumnName("required_permission")
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(widget => widget.Status)
                .HasColumnName("status")
                .HasMaxLength(50)
                .IsRequired();

            ConfigureTimestamps(entity);

            entity.HasIndex(widget => new { widget.AppCatalogItemId, widget.WidgetKey })
                .IsUnique()
                .HasDatabaseName("ix_widgets_app_id_widget_key");

            entity.HasIndex(widget => widget.RequiredPermission)
                .HasDatabaseName("ix_widgets_required_permission");

            entity.HasIndex(widget => widget.Status)
                .HasDatabaseName("ix_widgets_status");

            entity.HasOne(widget => widget.AppCatalogItem)
                .WithMany(app => app.Widgets)
                .HasForeignKey(widget => widget.AppCatalogItemId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("fk_widgets_app_catalog_items_app_id");
        });

        modelBuilder.Entity<WidgetAppDependency>(entity =>
        {
            entity.ToTable("widget_app_dependencies");

            entity.HasKey(dependency => dependency.Id).HasName("pk_widget_app_dependencies");

            entity.Property(dependency => dependency.Id)
                .HasColumnName("id")
                .ValueGeneratedNever();

            entity.Property(dependency => dependency.WidgetId)
                .HasColumnName("widget_id")
                .IsRequired();

            entity.Property(dependency => dependency.RequiredAppKey)
                .HasColumnName("required_app_key")
                .HasMaxLength(100)
                .IsRequired();

            ConfigureTimestamps(entity);

            entity.HasIndex(dependency => new { dependency.WidgetId, dependency.RequiredAppKey })
                .IsUnique()
                .HasDatabaseName("ix_widget_app_dependencies_widget_id_required_app_key");

            entity.HasIndex(dependency => dependency.RequiredAppKey)
                .HasDatabaseName("ix_widget_app_dependencies_required_app_key");

            entity.HasOne(dependency => dependency.Widget)
                .WithMany(widget => widget.Dependencies)
                .HasForeignKey(dependency => dependency.WidgetId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("fk_widget_app_dependencies_widgets_widget_id");
        });

        modelBuilder.Entity<Workspace>(entity =>
        {
            entity.ToTable("workspaces");

            entity.HasKey(workspace => workspace.Id).HasName("pk_workspaces");

            entity.Property(workspace => workspace.Id)
                .HasColumnName("id")
                .ValueGeneratedNever();

            entity.Property(workspace => workspace.OwnerUserId)
                .HasColumnName("owner_user_id")
                .IsRequired();

            entity.Property(workspace => workspace.BusinessUnitId)
                .HasColumnName("business_unit_id")
                .IsRequired();

            entity.Property(workspace => workspace.Name)
                .HasColumnName("name")
                .HasMaxLength(200)
                .IsRequired();

            ConfigureTimestamps(entity);

            entity.HasIndex(workspace => workspace.OwnerUserId)
                .HasDatabaseName("ix_workspaces_owner_user_id");

            entity.HasIndex(workspace => workspace.BusinessUnitId)
                .HasDatabaseName("ix_workspaces_business_unit_id");

            entity.HasOne(workspace => workspace.OwnerUser)
                .WithMany(user => user.Workspaces)
                .HasForeignKey(workspace => workspace.OwnerUserId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("fk_workspaces_users_owner_user_id");

            entity.HasOne(workspace => workspace.BusinessUnit)
                .WithMany(businessUnit => businessUnit.Workspaces)
                .HasForeignKey(workspace => workspace.BusinessUnitId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("fk_workspaces_business_units_business_unit_id");
        });

        modelBuilder.Entity<WorkspaceWidget>(entity =>
        {
            entity.ToTable("workspace_widgets");

            entity.HasKey(workspaceWidget => workspaceWidget.Id).HasName("pk_workspace_widgets");

            entity.Property(workspaceWidget => workspaceWidget.Id)
                .HasColumnName("id")
                .ValueGeneratedNever();

            entity.Property(workspaceWidget => workspaceWidget.WorkspaceId)
                .HasColumnName("workspace_id")
                .IsRequired();

            entity.Property(workspaceWidget => workspaceWidget.WidgetId)
                .HasColumnName("widget_id")
                .IsRequired();

            entity.Property(workspaceWidget => workspaceWidget.X)
                .HasColumnName("x")
                .IsRequired();

            entity.Property(workspaceWidget => workspaceWidget.Y)
                .HasColumnName("y")
                .IsRequired();

            entity.Property(workspaceWidget => workspaceWidget.Width)
                .HasColumnName("width")
                .IsRequired();

            entity.Property(workspaceWidget => workspaceWidget.Height)
                .HasColumnName("height")
                .IsRequired();

            entity.Property(workspaceWidget => workspaceWidget.ConfigJson)
                .HasColumnName("config_json")
                .HasColumnType("jsonb")
                .IsRequired();

            ConfigureTimestamps(entity);

            entity.HasIndex(workspaceWidget => workspaceWidget.WorkspaceId)
                .HasDatabaseName("ix_workspace_widgets_workspace_id");

            entity.HasIndex(workspaceWidget => workspaceWidget.WidgetId)
                .HasDatabaseName("ix_workspace_widgets_widget_id");

            entity.HasOne(workspaceWidget => workspaceWidget.Workspace)
                .WithMany(workspace => workspace.Widgets)
                .HasForeignKey(workspaceWidget => workspaceWidget.WorkspaceId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("fk_workspace_widgets_workspaces_workspace_id");

            entity.HasOne(workspaceWidget => workspaceWidget.Widget)
                .WithMany()
                .HasForeignKey(workspaceWidget => workspaceWidget.WidgetId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("fk_workspace_widgets_widgets_widget_id");
        });

        modelBuilder.Entity<WorkspaceShare>(entity =>
        {
            entity.ToTable("workspace_shares");

            entity.HasKey(share => share.Id).HasName("pk_workspace_shares");

            entity.Property(share => share.Id)
                .HasColumnName("id")
                .ValueGeneratedNever();

            entity.Property(share => share.WorkspaceId)
                .HasColumnName("workspace_id")
                .IsRequired();

            entity.Property(share => share.TargetType)
                .HasColumnName("target_type")
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(share => share.TargetId)
                .HasColumnName("target_id")
                .IsRequired();

            entity.Property(share => share.AccessLevel)
                .HasColumnName("access_level")
                .HasMaxLength(50)
                .IsRequired();

            ConfigureTimestamps(entity);

            entity.HasIndex(share => new { share.WorkspaceId, share.TargetType, share.TargetId })
                .IsUnique()
                .HasDatabaseName("ix_workspace_shares_workspace_id_target_type_target_id");

            entity.HasIndex(share => new { share.TargetType, share.TargetId })
                .HasDatabaseName("ix_workspace_shares_target_type_target_id");

            entity.HasOne(share => share.Workspace)
                .WithMany(workspace => workspace.Shares)
                .HasForeignKey(share => share.WorkspaceId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("fk_workspace_shares_workspaces_workspace_id");
        });

        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.ToTable("audit_logs");

            entity.HasKey(auditLog => auditLog.Id).HasName("pk_audit_logs");

            entity.Property(auditLog => auditLog.Id)
                .HasColumnName("id")
                .ValueGeneratedNever();

            entity.Property(auditLog => auditLog.EventType)
                .HasColumnName("event_type")
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(auditLog => auditLog.ActorUserId)
                .HasColumnName("actor_user_id");

            entity.Property(auditLog => auditLog.BusinessUnitId)
                .HasColumnName("business_unit_id");

            entity.Property(auditLog => auditLog.AppCatalogItemId)
                .HasColumnName("app_catalog_item_id");

            entity.Property(auditLog => auditLog.AppInstallationId)
                .HasColumnName("app_installation_id");

            entity.Property(auditLog => auditLog.DetailsJson)
                .HasColumnName("details_json")
                .HasColumnType("jsonb")
                .IsRequired();

            entity.Property(auditLog => auditLog.OccurredAt)
                .HasColumnName("occurred_at")
                .HasColumnType("timestamp with time zone")
                .IsRequired();

            ConfigureTimestamps(entity);

            entity.HasIndex(auditLog => auditLog.EventType)
                .HasDatabaseName("ix_audit_logs_event_type");

            entity.HasIndex(auditLog => auditLog.OccurredAt)
                .HasDatabaseName("ix_audit_logs_occurred_at");

            entity.HasIndex(auditLog => auditLog.ActorUserId)
                .HasDatabaseName("ix_audit_logs_actor_user_id");

            entity.HasIndex(auditLog => auditLog.BusinessUnitId)
                .HasDatabaseName("ix_audit_logs_business_unit_id");

            entity.HasIndex(auditLog => auditLog.AppCatalogItemId)
                .HasDatabaseName("ix_audit_logs_app_catalog_item_id");

            entity.HasIndex(auditLog => auditLog.AppInstallationId)
                .HasDatabaseName("ix_audit_logs_app_installation_id");

            entity.HasOne(auditLog => auditLog.ActorUser)
                .WithMany(user => user.AuditLogs)
                .HasForeignKey(auditLog => auditLog.ActorUserId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("fk_audit_logs_users_actor_user_id");

            entity.HasOne(auditLog => auditLog.BusinessUnit)
                .WithMany(businessUnit => businessUnit.AuditLogs)
                .HasForeignKey(auditLog => auditLog.BusinessUnitId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("fk_audit_logs_business_units_business_unit_id");

            entity.HasOne(auditLog => auditLog.AppCatalogItem)
                .WithMany()
                .HasForeignKey(auditLog => auditLog.AppCatalogItemId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("fk_audit_logs_app_catalog_items_app_catalog_item_id");

            entity.HasOne(auditLog => auditLog.AppInstallation)
                .WithMany()
                .HasForeignKey(auditLog => auditLog.AppInstallationId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("fk_audit_logs_app_installations_app_installation_id");
        });

        modelBuilder.Entity<TenantAdminAssignment>(entity =>
        {
            entity.ToTable("tenant_admin_assignments");

            entity.HasKey(assignment => assignment.Id).HasName("pk_tenant_admin_assignments");

            entity.Property(assignment => assignment.Id)
                .HasColumnName("id")
                .ValueGeneratedNever();

            entity.Property(assignment => assignment.UserId)
                .HasColumnName("user_id")
                .IsRequired();

            entity.Property(assignment => assignment.BusinessUnitId)
                .HasColumnName("business_unit_id")
                .IsRequired();

            ConfigureTimestamps(entity);

            entity.HasIndex(assignment => new { assignment.UserId, assignment.BusinessUnitId })
                .IsUnique()
                .HasDatabaseName("ix_tenant_admin_assignments_user_id_business_unit_id");

            entity.HasIndex(assignment => assignment.BusinessUnitId)
                .HasDatabaseName("ix_tenant_admin_assignments_business_unit_id");

            entity.HasOne(assignment => assignment.User)
                .WithMany(user => user.TenantAdminAssignments)
                .HasForeignKey(assignment => assignment.UserId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("fk_tenant_admin_assignments_users_user_id");

            entity.HasOne(assignment => assignment.BusinessUnit)
                .WithMany(businessUnit => businessUnit.TenantAdminAssignments)
                .HasForeignKey(assignment => assignment.BusinessUnitId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("fk_tenant_admin_assignments_business_units_business_unit_id");
        });

        modelBuilder.Entity<TenantBrandingSettings>(entity =>
        {
            entity.ToTable("tenant_branding_settings");

            entity.HasKey(settings => settings.Id).HasName("pk_tenant_branding_settings");

            entity.Property(settings => settings.Id)
                .HasColumnName("id")
                .ValueGeneratedNever();

            entity.Property(settings => settings.BusinessUnitId)
                .HasColumnName("business_unit_id")
                .IsRequired();

            entity.Property(settings => settings.DisplayNameOverride)
                .HasColumnName("display_name_override")
                .HasMaxLength(200);

            entity.Property(settings => settings.LogoUrl)
                .HasColumnName("logo_url")
                .HasColumnType("text");

            entity.Property(settings => settings.BackgroundImageUrl)
                .HasColumnName("background_image_url")
                .HasColumnType("text");

            entity.Property(settings => settings.BackgroundColor)
                .HasColumnName("background_color")
                .HasMaxLength(20);

            entity.Property(settings => settings.PrimaryColor)
                .HasColumnName("primary_color")
                .HasMaxLength(20);

            entity.Property(settings => settings.AccentColor)
                .HasColumnName("accent_color")
                .HasMaxLength(20);

            entity.Property(settings => settings.SurfaceColor)
                .HasColumnName("surface_color")
                .HasMaxLength(20);

            ConfigureTimestamps(entity);

            entity.HasIndex(settings => settings.BusinessUnitId)
                .IsUnique()
                .HasDatabaseName("ix_tenant_branding_settings_business_unit_id");

            entity.HasOne(settings => settings.BusinessUnit)
                .WithMany(businessUnit => businessUnit.BrandingSettings)
                .HasForeignKey(settings => settings.BusinessUnitId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("fk_tenant_branding_settings_business_units_business_unit_id");
        });

        modelBuilder.Entity<TenantAnnouncement>(entity =>
        {
            entity.ToTable("tenant_announcements");

            entity.HasKey(announcement => announcement.Id).HasName("pk_tenant_announcements");

            entity.Property(announcement => announcement.Id)
                .HasColumnName("id")
                .ValueGeneratedNever();

            entity.Property(announcement => announcement.BusinessUnitId)
                .HasColumnName("business_unit_id")
                .IsRequired();

            entity.Property(announcement => announcement.Title)
                .HasColumnName("title")
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(announcement => announcement.Message)
                .HasColumnName("message")
                .HasMaxLength(1000)
                .IsRequired();

            entity.Property(announcement => announcement.Tone)
                .HasColumnName("tone")
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(announcement => announcement.IsEnabled)
                .HasColumnName("is_enabled")
                .IsRequired();

            entity.Property(announcement => announcement.StartsAt)
                .HasColumnName("starts_at")
                .HasColumnType("timestamp with time zone");

            entity.Property(announcement => announcement.EndsAt)
                .HasColumnName("ends_at")
                .HasColumnType("timestamp with time zone");

            entity.Property(announcement => announcement.IsDismissible)
                .HasColumnName("is_dismissible")
                .IsRequired();

            ConfigureTimestamps(entity);

            entity.HasIndex(announcement => announcement.BusinessUnitId)
                .IsUnique()
                .HasDatabaseName("ix_tenant_announcements_business_unit_id");

            entity.HasOne(announcement => announcement.BusinessUnit)
                .WithMany(businessUnit => businessUnit.Announcements)
                .HasForeignKey(announcement => announcement.BusinessUnitId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("fk_tenant_announcements_business_units_business_unit_id");
        });

        modelBuilder.Entity<TenantWidgetAvailability>(entity =>
        {
            entity.ToTable("tenant_widget_availabilities");

            entity.HasKey(availability => availability.Id).HasName("pk_tenant_widget_availabilities");

            entity.Property(availability => availability.Id)
                .HasColumnName("id")
                .ValueGeneratedNever();

            entity.Property(availability => availability.BusinessUnitId)
                .HasColumnName("business_unit_id")
                .IsRequired();

            entity.Property(availability => availability.WidgetId)
                .HasColumnName("widget_id")
                .IsRequired();

            entity.Property(availability => availability.IsEnabled)
                .HasColumnName("is_enabled")
                .HasDefaultValue(true)
                .IsRequired();

            ConfigureTimestamps(entity);

            entity.HasIndex(availability => new { availability.BusinessUnitId, availability.WidgetId })
                .IsUnique()
                .HasDatabaseName("ix_tenant_widget_availabilities_business_unit_id_widget_id");

            entity.HasIndex(availability => availability.WidgetId)
                .HasDatabaseName("ix_tenant_widget_availabilities_widget_id");

            entity.HasOne(availability => availability.BusinessUnit)
                .WithMany(businessUnit => businessUnit.WidgetAvailabilities)
                .HasForeignKey(availability => availability.BusinessUnitId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("fk_tenant_widget_availabilities_business_units_business_unit_id");

            entity.HasOne(availability => availability.Widget)
                .WithMany(widget => widget.TenantAvailabilities)
                .HasForeignKey(availability => availability.WidgetId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("fk_tenant_widget_availabilities_widgets_widget_id");
        });

        modelBuilder.Entity<OrganizationUnit>(entity =>
        {
            entity.ToTable("organization_units");

            entity.HasKey(unit => unit.Id).HasName("pk_organization_units");

            entity.Property(unit => unit.Id)
                .HasColumnName("id")
                .ValueGeneratedNever();

            entity.Property(unit => unit.BusinessUnitId)
                .HasColumnName("business_unit_id")
                .IsRequired();

            entity.Property(unit => unit.ParentOrganizationUnitId)
                .HasColumnName("parent_organization_unit_id");

            entity.Property(unit => unit.Code)
                .HasColumnName("code")
                .HasMaxLength(64)
                .IsRequired();

            entity.Property(unit => unit.Name)
                .HasColumnName("name")
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(unit => unit.Type)
                .HasColumnName("type")
                .HasMaxLength(50)
                .IsRequired();

            ConfigureTimestamps(entity);

            entity.HasIndex(unit => new { unit.BusinessUnitId, unit.Code })
                .IsUnique()
                .HasDatabaseName("ix_organization_units_business_unit_id_code");

            entity.HasIndex(unit => unit.ParentOrganizationUnitId)
                .HasDatabaseName("ix_organization_units_parent_organization_unit_id");

            entity.HasOne(unit => unit.BusinessUnit)
                .WithMany()
                .HasForeignKey(unit => unit.BusinessUnitId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("fk_organization_units_business_units_business_unit_id");

            entity.HasOne(unit => unit.ParentOrganizationUnit)
                .WithMany(unit => unit.Children)
                .HasForeignKey(unit => unit.ParentOrganizationUnitId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("fk_organization_units_organization_units_parent_id");
        });

        modelBuilder.Entity<WorkflowDefinition>(entity =>
        {
            entity.ToTable("workflow_definitions");

            entity.HasKey(definition => definition.Id).HasName("pk_workflow_definitions");

            entity.Property(definition => definition.Id)
                .HasColumnName("id")
                .ValueGeneratedNever();

            entity.Property(definition => definition.BusinessUnitId)
                .HasColumnName("business_unit_id")
                .IsRequired();

            entity.Property(definition => definition.WorkflowKey)
                .HasColumnName("workflow_key")
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(definition => definition.Name)
                .HasColumnName("name")
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(definition => definition.Description)
                .HasColumnName("description")
                .HasMaxLength(1000)
                .IsRequired();

            entity.Property(definition => definition.ModuleKey)
                .HasColumnName("module_key")
                .HasMaxLength(100);

            entity.Property(definition => definition.IsEnabled)
                .HasColumnName("is_enabled")
                .IsRequired();

            entity.Property(definition => definition.DefinitionJson)
                .HasColumnName("definition_json")
                .HasColumnType("jsonb")
                .IsRequired();

            ConfigureTimestamps(entity);

            entity.HasIndex(definition => new { definition.BusinessUnitId, definition.WorkflowKey })
                .IsUnique()
                .HasDatabaseName("ix_workflow_definitions_business_unit_id_workflow_key");

            entity.HasOne(definition => definition.BusinessUnit)
                .WithMany()
                .HasForeignKey(definition => definition.BusinessUnitId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("fk_workflow_definitions_business_units_business_unit_id");
        });

        modelBuilder.Entity<WorkflowInstance>(entity =>
        {
            entity.ToTable("workflow_instances");

            entity.HasKey(instance => instance.Id).HasName("pk_workflow_instances");

            entity.Property(instance => instance.Id)
                .HasColumnName("id")
                .ValueGeneratedNever();

            entity.Property(instance => instance.WorkflowDefinitionId)
                .HasColumnName("workflow_definition_id")
                .IsRequired();

            entity.Property(instance => instance.BusinessUnitId)
                .HasColumnName("business_unit_id")
                .IsRequired();

            entity.Property(instance => instance.SubjectType)
                .HasColumnName("subject_type")
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(instance => instance.SubjectId)
                .HasColumnName("subject_id")
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(instance => instance.Title)
                .HasColumnName("title")
                .HasMaxLength(300)
                .IsRequired();

            entity.Property(instance => instance.Status)
                .HasColumnName("status")
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(instance => instance.StartedByUserId)
                .HasColumnName("started_by_user_id");

            entity.Property(instance => instance.StartedAt)
                .HasColumnName("started_at")
                .HasColumnType("timestamp with time zone")
                .IsRequired();

            entity.Property(instance => instance.CompletedAt)
                .HasColumnName("completed_at")
                .HasColumnType("timestamp with time zone");

            ConfigureTimestamps(entity);

            entity.HasIndex(instance => instance.BusinessUnitId)
                .HasDatabaseName("ix_workflow_instances_business_unit_id");

            entity.HasIndex(instance => new { instance.SubjectType, instance.SubjectId })
                .HasDatabaseName("ix_workflow_instances_subject_type_subject_id");

            entity.HasOne(instance => instance.WorkflowDefinition)
                .WithMany(definition => definition.Instances)
                .HasForeignKey(instance => instance.WorkflowDefinitionId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("fk_workflow_instances_workflow_definitions_workflow_definition_id");

            entity.HasOne(instance => instance.BusinessUnit)
                .WithMany()
                .HasForeignKey(instance => instance.BusinessUnitId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("fk_workflow_instances_business_units_business_unit_id");

            entity.HasOne(instance => instance.StartedByUser)
                .WithMany()
                .HasForeignKey(instance => instance.StartedByUserId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("fk_workflow_instances_users_started_by_user_id");
        });

        modelBuilder.Entity<WorkflowTask>(entity =>
        {
            entity.ToTable("workflow_tasks");

            entity.HasKey(task => task.Id).HasName("pk_workflow_tasks");

            entity.Property(task => task.Id)
                .HasColumnName("id")
                .ValueGeneratedNever();

            entity.Property(task => task.WorkflowInstanceId)
                .HasColumnName("workflow_instance_id")
                .IsRequired();

            entity.Property(task => task.AssignedToUserId)
                .HasColumnName("assigned_to_user_id");

            entity.Property(task => task.AssignedToTeamId)
                .HasColumnName("assigned_to_team_id");

            entity.Property(task => task.Title)
                .HasColumnName("title")
                .HasMaxLength(300)
                .IsRequired();

            entity.Property(task => task.Status)
                .HasColumnName("status")
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(task => task.RequiredRole)
                .HasColumnName("required_role")
                .HasMaxLength(100);

            entity.Property(task => task.DueAt)
                .HasColumnName("due_at")
                .HasColumnType("timestamp with time zone");

            entity.Property(task => task.CompletedAt)
                .HasColumnName("completed_at")
                .HasColumnType("timestamp with time zone");

            ConfigureTimestamps(entity);

            entity.HasIndex(task => task.WorkflowInstanceId)
                .HasDatabaseName("ix_workflow_tasks_workflow_instance_id");

            entity.HasIndex(task => task.AssignedToUserId)
                .HasDatabaseName("ix_workflow_tasks_assigned_to_user_id");

            entity.HasIndex(task => task.AssignedToTeamId)
                .HasDatabaseName("ix_workflow_tasks_assigned_to_team_id");

            entity.HasOne(task => task.WorkflowInstance)
                .WithMany(instance => instance.Tasks)
                .HasForeignKey(task => task.WorkflowInstanceId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("fk_workflow_tasks_workflow_instances_workflow_instance_id");

            entity.HasOne(task => task.AssignedToUser)
                .WithMany()
                .HasForeignKey(task => task.AssignedToUserId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("fk_workflow_tasks_users_assigned_to_user_id");

            entity.HasOne(task => task.AssignedToTeam)
                .WithMany()
                .HasForeignKey(task => task.AssignedToTeamId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("fk_workflow_tasks_teams_assigned_to_team_id");
        });

        modelBuilder.Entity<ApprovalDecision>(entity =>
        {
            entity.ToTable("approval_decisions");

            entity.HasKey(decision => decision.Id).HasName("pk_approval_decisions");

            entity.Property(decision => decision.Id)
                .HasColumnName("id")
                .ValueGeneratedNever();

            entity.Property(decision => decision.WorkflowTaskId)
                .HasColumnName("workflow_task_id")
                .IsRequired();

            entity.Property(decision => decision.DecidedByUserId)
                .HasColumnName("decided_by_user_id")
                .IsRequired();

            entity.Property(decision => decision.Decision)
                .HasColumnName("decision")
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(decision => decision.Comment)
                .HasColumnName("comment")
                .HasMaxLength(1000);

            entity.Property(decision => decision.DecidedAt)
                .HasColumnName("decided_at")
                .HasColumnType("timestamp with time zone")
                .IsRequired();

            ConfigureTimestamps(entity);

            entity.HasIndex(decision => decision.WorkflowTaskId)
                .HasDatabaseName("ix_approval_decisions_workflow_task_id");

            entity.HasIndex(decision => decision.DecidedByUserId)
                .HasDatabaseName("ix_approval_decisions_decided_by_user_id");

            entity.HasOne(decision => decision.WorkflowTask)
                .WithMany(task => task.Decisions)
                .HasForeignKey(decision => decision.WorkflowTaskId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("fk_approval_decisions_workflow_tasks_workflow_task_id");

            entity.HasOne(decision => decision.DecidedByUser)
                .WithMany()
                .HasForeignKey(decision => decision.DecidedByUserId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("fk_approval_decisions_users_decided_by_user_id");
        });

        modelBuilder.Entity<EvidenceItem>(entity =>
        {
            entity.ToTable("evidence_items");

            entity.HasKey(evidence => evidence.Id).HasName("pk_evidence_items");

            entity.Property(evidence => evidence.Id)
                .HasColumnName("id")
                .ValueGeneratedNever();

            entity.Property(evidence => evidence.BusinessUnitId)
                .HasColumnName("business_unit_id")
                .IsRequired();

            entity.Property(evidence => evidence.SourceModuleKey)
                .HasColumnName("source_module_key")
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(evidence => evidence.SubjectType)
                .HasColumnName("subject_type")
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(evidence => evidence.SubjectId)
                .HasColumnName("subject_id")
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(evidence => evidence.EvidenceType)
                .HasColumnName("evidence_type")
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(evidence => evidence.Title)
                .HasColumnName("title")
                .HasMaxLength(300)
                .IsRequired();

            entity.Property(evidence => evidence.Description)
                .HasColumnName("description")
                .HasMaxLength(2000)
                .IsRequired();

            entity.Property(evidence => evidence.CreatedByUserId)
                .HasColumnName("created_by_user_id");

            ConfigureTimestamps(entity);

            entity.HasIndex(evidence => evidence.BusinessUnitId)
                .HasDatabaseName("ix_evidence_items_business_unit_id");

            entity.HasIndex(evidence => new { evidence.SubjectType, evidence.SubjectId })
                .HasDatabaseName("ix_evidence_items_subject_type_subject_id");

            entity.HasOne(evidence => evidence.BusinessUnit)
                .WithMany()
                .HasForeignKey(evidence => evidence.BusinessUnitId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("fk_evidence_items_business_units_business_unit_id");

            entity.HasOne(evidence => evidence.CreatedByUser)
                .WithMany()
                .HasForeignKey(evidence => evidence.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("fk_evidence_items_users_created_by_user_id");
        });

        modelBuilder.Entity<AttachmentReference>(entity =>
        {
            entity.ToTable("attachment_references");

            entity.HasKey(attachment => attachment.Id).HasName("pk_attachment_references");

            entity.Property(attachment => attachment.Id)
                .HasColumnName("id")
                .ValueGeneratedNever();

            entity.Property(attachment => attachment.EvidenceItemId)
                .HasColumnName("evidence_item_id")
                .IsRequired();

            entity.Property(attachment => attachment.FileName)
                .HasColumnName("file_name")
                .HasMaxLength(300)
                .IsRequired();

            entity.Property(attachment => attachment.ContentType)
                .HasColumnName("content_type")
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(attachment => attachment.StorageProvider)
                .HasColumnName("storage_provider")
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(attachment => attachment.StorageKey)
                .HasColumnName("storage_key")
                .HasMaxLength(500)
                .IsRequired();

            entity.Property(attachment => attachment.SizeBytes)
                .HasColumnName("size_bytes")
                .IsRequired();

            ConfigureTimestamps(entity);

            entity.HasIndex(attachment => attachment.EvidenceItemId)
                .HasDatabaseName("ix_attachment_references_evidence_item_id");

            entity.HasOne(attachment => attachment.EvidenceItem)
                .WithMany(evidence => evidence.Attachments)
                .HasForeignKey(attachment => attachment.EvidenceItemId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("fk_attachment_references_evidence_items_evidence_item_id");
        });

        modelBuilder.Entity<OperationalComment>(entity =>
        {
            entity.ToTable("operational_comments");

            entity.HasKey(comment => comment.Id).HasName("pk_operational_comments");

            entity.Property(comment => comment.Id)
                .HasColumnName("id")
                .ValueGeneratedNever();

            entity.Property(comment => comment.BusinessUnitId)
                .HasColumnName("business_unit_id")
                .IsRequired();

            entity.Property(comment => comment.SubjectType)
                .HasColumnName("subject_type")
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(comment => comment.SubjectId)
                .HasColumnName("subject_id")
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(comment => comment.Body)
                .HasColumnName("body")
                .HasMaxLength(2000)
                .IsRequired();

            entity.Property(comment => comment.AuthorUserId)
                .HasColumnName("author_user_id");

            ConfigureTimestamps(entity);

            entity.HasIndex(comment => comment.BusinessUnitId)
                .HasDatabaseName("ix_operational_comments_business_unit_id");

            entity.HasIndex(comment => new { comment.SubjectType, comment.SubjectId })
                .HasDatabaseName("ix_operational_comments_subject_type_subject_id");

            entity.HasOne(comment => comment.BusinessUnit)
                .WithMany()
                .HasForeignKey(comment => comment.BusinessUnitId)
                .OnDelete(DeleteBehavior.Cascade)
                .HasConstraintName("fk_operational_comments_business_units_business_unit_id");

            entity.HasOne(comment => comment.AuthorUser)
                .WithMany()
                .HasForeignKey(comment => comment.AuthorUserId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("fk_operational_comments_users_author_user_id");
        });
    }

    private static void ConfigureTimestamps<TEntity>(Microsoft.EntityFrameworkCore.Metadata.Builders.EntityTypeBuilder<TEntity> entity)
        where TEntity : class, IHasTimestamps
    {
        entity.Property(item => item.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamp with time zone")
            .HasDefaultValueSql("now()")
            .IsRequired();

        entity.Property(item => item.UpdatedAt)
            .HasColumnName("updated_at")
            .HasColumnType("timestamp with time zone")
            .HasDefaultValueSql("now()")
            .IsRequired();
    }

    private void SetTimestamps()
    {
        var now = DateTimeOffset.UtcNow;

        foreach (var entry in ChangeTracker.Entries<IHasTimestamps>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAt = now;
                entry.Entity.UpdatedAt = now;
            }

            if (entry.State == EntityState.Modified)
            {
                entry.Property(entity => entity.CreatedAt).IsModified = false;
                entry.Entity.UpdatedAt = now;
            }
        }
    }
}
