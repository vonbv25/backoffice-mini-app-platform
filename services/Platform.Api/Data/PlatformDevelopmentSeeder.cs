using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Platform.Api.AppCatalog;
using Platform.Api.Apps;
using Platform.Api.Authorization;
using Platform.Api.Entities;
using Platform.Api.Widgets;

namespace Platform.Api.Data;

public static class PlatformDevelopmentSeeder
{
    private static readonly Guid AdminUserId = Guid.Parse("01000000-0000-0000-0000-000000000001");
    private static readonly Guid RegularUserId = Guid.Parse("01000000-0000-0000-0000-000000000002");
    private static readonly Guid BusinessUnitId = Guid.Parse("02000000-0000-0000-0000-000000000001");
    private static readonly Guid TeamId = Guid.Parse("03000000-0000-0000-0000-000000000001");
    private static readonly Guid AdminMembershipId = Guid.Parse("04000000-0000-0000-0000-000000000001");
    private static readonly Guid RegularMembershipId = Guid.Parse("04000000-0000-0000-0000-000000000002");
    private static readonly Guid AdminRoleId = Guid.Parse("05000000-0000-0000-0000-000000000001");
    private static readonly Guid UserRoleId = Guid.Parse("05000000-0000-0000-0000-000000000002");
    private static readonly Guid TenantAdminRoleId = Guid.Parse("05000000-0000-0000-0000-000000000003");
    private static readonly Guid AdminUserRoleId = Guid.Parse("06000000-0000-0000-0000-000000000001");
    private static readonly Guid AdminUserBaseRoleId = Guid.Parse("06000000-0000-0000-0000-000000000002");
    private static readonly Guid RegularUserRoleId = Guid.Parse("06000000-0000-0000-0000-000000000003");
    private static readonly Guid RegularTenantAdminUserRoleId = Guid.Parse("06000000-0000-0000-0000-000000000004");
    private static readonly Guid RegularTenantAdminAssignmentId = Guid.Parse("0b000000-0000-0000-0000-000000000001");
    private static readonly Guid CorporateBrandingSettingsId = Guid.Parse("0b000000-0000-0000-0000-000000000002");
    private static readonly Guid CorporateAnnouncementId = Guid.Parse("0b000000-0000-0000-0000-000000000003");
    private static readonly Guid ProcurementAppId = Guid.Parse("07000000-0000-0000-0000-000000000001");
    private static readonly Guid DocumentTrackingAppId = Guid.Parse("07000000-0000-0000-0000-000000000002");
    private static readonly Guid WorkflowBuilderAppId = Guid.Parse("07000000-0000-0000-0000-000000000003");
    private static readonly Guid ComplianceVaultAppId = Guid.Parse("07000000-0000-0000-0000-000000000004");
    private static readonly Guid CaseManagementAppId = Guid.Parse("07000000-0000-0000-0000-000000000005");
    private static readonly Guid RemittanceOpsAppId = Guid.Parse("07000000-0000-0000-0000-000000000006");
    private static readonly Guid ConnectorMarketplaceAppId = Guid.Parse("07000000-0000-0000-0000-000000000007");
    private static readonly Guid ProcurementInstallationId = Guid.Parse("0a000000-0000-0000-0000-000000000001");
    private static readonly Guid DocumentTrackingInstallationId = Guid.Parse("0a000000-0000-0000-0000-000000000002");
    private static readonly Guid ProcurementRequestStatusWidgetId = Guid.Parse("09000000-0000-0000-0000-000000000100");
    private static readonly Guid ProcurementSpendTrendWidgetId = Guid.Parse("09000000-0000-0000-0000-000000000110");
    private static readonly Guid DocumentStatusSummaryWidgetId = Guid.Parse("09000000-0000-0000-0000-000000000200");
    private static readonly Guid DocumentAgingWidgetId = Guid.Parse("09000000-0000-0000-0000-000000000210");
    private static readonly Guid HeadquartersOrgUnitId = Guid.Parse("0c000000-0000-0000-0000-000000000001");
    private static readonly Guid ManilaBranchOrgUnitId = Guid.Parse("0c000000-0000-0000-0000-000000000002");
    private static readonly Guid ComplianceOrgUnitId = Guid.Parse("0c000000-0000-0000-0000-000000000003");
    private static readonly Guid DocumentWorkflowDefinitionId = Guid.Parse("0d000000-0000-0000-0000-000000000001");
    private static readonly Guid EvidenceWorkflowDefinitionId = Guid.Parse("0d000000-0000-0000-0000-000000000002");
    private static readonly Guid ExceptionWorkflowDefinitionId = Guid.Parse("0d000000-0000-0000-0000-000000000003");
    private static readonly Guid DocumentWorkflowInstanceId = Guid.Parse("0e000000-0000-0000-0000-000000000001");
    private static readonly Guid KycWorkflowInstanceId = Guid.Parse("0e000000-0000-0000-0000-000000000002");
    private static readonly Guid DocumentApprovalTaskId = Guid.Parse("0f000000-0000-0000-0000-000000000001");
    private static readonly Guid KycReviewTaskId = Guid.Parse("0f000000-0000-0000-0000-000000000002");
    private static readonly Guid AuditEvidenceItemId = Guid.Parse("11000000-0000-0000-0000-000000000001");
    private static readonly Guid AuditAttachmentReferenceId = Guid.Parse("12000000-0000-0000-0000-000000000001");
    private static readonly Guid OperationalCommentId = Guid.Parse("13000000-0000-0000-0000-000000000001");

    public static async Task MigrateAndSeedPlatformDevelopmentDataAsync(this WebApplication app)
    {
        if (!app.Environment.IsDevelopment() && !app.Environment.IsPoc())
        {
            return;
        }

        await using var scope = app.Services.CreateAsyncScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
        var logger = scope.ServiceProvider
            .GetRequiredService<ILoggerFactory>()
            .CreateLogger("PlatformDevelopmentSeeder");

        if (dbContext.Database.IsSqlite())
        {
            await dbContext.Database.EnsureCreatedAsync();
        }
        else if (dbContext.Database.IsRelational())
        {
            await dbContext.Database.MigrateAsync();
        }
        else
        {
            await dbContext.Database.EnsureCreatedAsync();
        }

        await SeedConfiguredAsync(dbContext, logger, PlatformSeedOptions.FromConfiguration(app.Configuration));
    }

    private static Task SeedAsync(PlatformDbContext dbContext, ILogger logger) =>
        SeedConfiguredAsync(dbContext, logger, PlatformSeedOptions.LocalDefaults);

    private static async Task SeedConfiguredAsync(
        PlatformDbContext dbContext,
        ILogger logger,
        PlatformSeedOptions seedOptions)
    {
        var adminUser = await dbContext.Users.SingleOrDefaultAsync(user => user.Email == "admin@local.backoffice");
        if (adminUser is null)
        {
            adminUser = new User
            {
                Id = AdminUserId,
                Email = "admin@local.backoffice",
                DisplayName = "Local Admin",
                IsAdmin = true
            };

            dbContext.Users.Add(adminUser);
        }
        else
        {
            adminUser.DisplayName = "Local Admin";
            adminUser.IsAdmin = true;
        }

        var regularUser = await dbContext.Users.SingleOrDefaultAsync(user => user.Email == "user@local.backoffice");
        if (regularUser is null)
        {
            regularUser = new User
            {
                Id = RegularUserId,
                Email = "user@local.backoffice",
                DisplayName = "Local User",
                IsAdmin = false
            };

            dbContext.Users.Add(regularUser);
        }
        else
        {
            regularUser.DisplayName = "Local User";
            regularUser.IsAdmin = false;
        }

        var businessUnit = await dbContext.BusinessUnits.SingleOrDefaultAsync(unit => unit.Code == "CORP");
        if (businessUnit is null)
        {
            businessUnit = new BusinessUnit
            {
                Id = BusinessUnitId,
                Code = "CORP",
                Name = "Corporate Services"
            };

            dbContext.BusinessUnits.Add(businessUnit);
        }
        else
        {
            businessUnit.Name = "Corporate Services";
        }

        var team = await dbContext.Teams.SingleOrDefaultAsync(item =>
            item.BusinessUnitId == businessUnit.Id && item.Name == "Operations");
        if (team is null)
        {
            team = new Team
            {
                Id = TeamId,
                BusinessUnitId = businessUnit.Id,
                Name = "Operations"
            };

            dbContext.Teams.Add(team);
        }

        await dbContext.SaveChangesAsync();

        await EnsureMembershipAsync(dbContext, AdminMembershipId, team.Id, adminUser.Id);
        await EnsureMembershipAsync(dbContext, RegularMembershipId, team.Id, regularUser.Id);
        var adminRole = await EnsureRoleAsync(
            dbContext,
            AdminRoleId,
            PlatformRoles.Admin,
            "Can administer platform-owned resources.");
        var userRole = await EnsureRoleAsync(
            dbContext,
            UserRoleId,
            PlatformRoles.User,
            "Can access the platform shell.");
        var tenantAdminRole = await EnsureRoleAsync(
            dbContext,
            TenantAdminRoleId,
            PlatformRoles.TenantAdmin,
            "Can manage assigned tenant app, widget, branding, and announcement settings.");

        await EnsureUserRoleAsync(dbContext, AdminUserRoleId, adminUser.Id, adminRole.Id);
        await EnsureUserRoleAsync(dbContext, AdminUserBaseRoleId, adminUser.Id, userRole.Id);
        await EnsureUserRoleAsync(dbContext, RegularUserRoleId, regularUser.Id, userRole.Id);
        await EnsureUserRoleAsync(dbContext, RegularTenantAdminUserRoleId, regularUser.Id, tenantAdminRole.Id);
        await EnsureTenantAdminAssignmentAsync(
            dbContext,
            RegularTenantAdminAssignmentId,
            regularUser.Id,
            businessUnit.Id);
        await EnsureTenantBrandingDefaultsAsync(dbContext, CorporateBrandingSettingsId, businessUnit.Id);
        await EnsureTenantAnnouncementDefaultsAsync(dbContext, CorporateAnnouncementId, businessUnit.Id);
        await EnsureFintechOperationsFoundationAsync(dbContext, businessUnit.Id, team.Id, adminUser.Id, regularUser.Id);
        AppCatalogItem? procurementApp = null;
        if (seedOptions.SeedProcurement)
        {
            procurementApp = await EnsureProcurementCatalogItemAsync(dbContext, seedOptions.Procurement);
        }

        AppCatalogItem? documentTrackingApp = null;
        if (seedOptions.SeedDocumentTracking)
        {
            documentTrackingApp = await EnsureDocumentTrackingCatalogItemAsync(dbContext, seedOptions.DocumentTracking);
        }

        await EnsureFutureOperationsModuleCatalogAsync(dbContext);
        await EnsurePlatformWidgetCatalogAsync(dbContext);

        if (procurementApp is not null)
        {
            await EnsureProcurementLocalAvailabilityAsync(dbContext, procurementApp, seedOptions.Procurement);
        }

        if (documentTrackingApp is not null)
        {
            await EnsureDocumentTrackingLocalAvailabilityAsync(dbContext, documentTrackingApp, seedOptions.DocumentTracking);
        }

        await dbContext.SaveChangesAsync();

        logger.LogInformation("Platform development seed data is up to date.");
    }

    private static async Task<Role> EnsureRoleAsync(
        PlatformDbContext dbContext,
        Guid roleId,
        string name,
        string description)
    {
        var role = await dbContext.Roles.SingleOrDefaultAsync(item => item.Name == name);
        if (role is null)
        {
            role = new Role
            {
                Id = roleId,
                Name = name,
                Description = description
            };

            dbContext.Roles.Add(role);
        }
        else
        {
            role.Description = description;
        }

        await dbContext.SaveChangesAsync();

        return role;
    }

    private static async Task EnsureMembershipAsync(
        PlatformDbContext dbContext,
        Guid membershipId,
        Guid teamId,
        Guid userId)
    {
        var membershipExists = await dbContext.TeamMembers.AnyAsync(teamMember =>
            teamMember.TeamId == teamId && teamMember.UserId == userId);

        if (membershipExists)
        {
            return;
        }

        dbContext.TeamMembers.Add(new TeamMember
        {
            Id = membershipId,
            TeamId = teamId,
            UserId = userId
        });
    }

    private static async Task EnsureUserRoleAsync(
        PlatformDbContext dbContext,
        Guid userRoleId,
        Guid userId,
        Guid roleId)
    {
        var userRoleExists = await dbContext.UserRoles.AnyAsync(userRole =>
            userRole.UserId == userId && userRole.RoleId == roleId);

        if (userRoleExists)
        {
            return;
        }

        dbContext.UserRoles.Add(new UserRole
        {
            Id = userRoleId,
            UserId = userId,
            RoleId = roleId
        });
    }

    private static async Task EnsureTenantAdminAssignmentAsync(
        PlatformDbContext dbContext,
        Guid assignmentId,
        Guid userId,
        Guid businessUnitId)
    {
        var exists = await dbContext.TenantAdminAssignments.AnyAsync(assignment =>
            assignment.UserId == userId && assignment.BusinessUnitId == businessUnitId);
        if (exists)
        {
            return;
        }

        dbContext.TenantAdminAssignments.Add(new TenantAdminAssignment
        {
            Id = assignmentId,
            UserId = userId,
            BusinessUnitId = businessUnitId
        });
    }

    private static async Task EnsureTenantBrandingDefaultsAsync(
        PlatformDbContext dbContext,
        Guid settingsId,
        Guid businessUnitId)
    {
        var settings = await dbContext.TenantBrandingSettings
            .SingleOrDefaultAsync(item => item.BusinessUnitId == businessUnitId);
        if (settings is null)
        {
            dbContext.TenantBrandingSettings.Add(new TenantBrandingSettings
            {
                Id = settingsId,
                BusinessUnitId = businessUnitId,
                DisplayNameOverride = "Corporate Services",
                BackgroundColor = "#f4f7fb",
                PrimaryColor = "#174ea6",
                AccentColor = "#0f766e",
                SurfaceColor = "#ffffff"
            });
        }
    }

    private static async Task EnsureTenantAnnouncementDefaultsAsync(
        PlatformDbContext dbContext,
        Guid announcementId,
        Guid businessUnitId)
    {
        var announcement = await dbContext.TenantAnnouncements
            .SingleOrDefaultAsync(item => item.BusinessUnitId == businessUnitId);
        if (announcement is null)
        {
            dbContext.TenantAnnouncements.Add(new TenantAnnouncement
            {
                Id = announcementId,
                BusinessUnitId = businessUnitId,
                Title = "Welcome to your backoffice workspace",
                Message = "Local tenant branding and announcements are ready for admin customization.",
                Tone = "info",
                IsEnabled = false,
                IsDismissible = true
            });
        }
    }

    private static async Task EnsureFintechOperationsFoundationAsync(
        PlatformDbContext dbContext,
        Guid businessUnitId,
        Guid teamId,
        Guid adminUserId,
        Guid regularUserId)
    {
        await EnsureOrganizationUnitAsync(
            dbContext,
            HeadquartersOrgUnitId,
            businessUnitId,
            parentOrganizationUnitId: null,
            "HQ",
            "Head Office",
            "subsidiary");
        await EnsureOrganizationUnitAsync(
            dbContext,
            ManilaBranchOrgUnitId,
            businessUnitId,
            HeadquartersOrgUnitId,
            "MNL",
            "Manila Operations Branch",
            "branch");
        await EnsureOrganizationUnitAsync(
            dbContext,
            ComplianceOrgUnitId,
            businessUnitId,
            HeadquartersOrgUnitId,
            "COMP",
            "Compliance Operations",
            "department");

        await EnsureWorkflowDefinitionAsync(
            dbContext,
            DocumentWorkflowDefinitionId,
            businessUnitId,
            "document-maker-checker",
            "Document maker-checker review",
            "Routes operational documents through maker-checker review before archive.",
            "document-tracking",
            true,
            """
            {"steps":[{"key":"maker-review","role":"maker"},{"key":"checker-approval","role":"checker"},{"key":"archive","role":"records"}],"slaHours":48}
            """);
        await EnsureWorkflowDefinitionAsync(
            dbContext,
            EvidenceWorkflowDefinitionId,
            businessUnitId,
            "audit-evidence-review",
            "Audit evidence review",
            "Collects and validates evidence packs for compliance-ready export.",
            "platform",
            true,
            """
            {"steps":[{"key":"collect-evidence","role":"operations"},{"key":"compliance-review","role":"auditor"}],"slaHours":72}
            """);
        await EnsureWorkflowDefinitionAsync(
            dbContext,
            ExceptionWorkflowDefinitionId,
            businessUnitId,
            "operations-exception-routing",
            "Operations exception routing",
            "Routes settlement, callback, and document exceptions to the right operations queue.",
            "platform",
            true,
            """
            {"steps":[{"key":"triage","role":"operations"},{"key":"resolve","role":"owner"},{"key":"close","role":"checker"}],"slaHours":24}
            """);

        await EnsureWorkflowInstanceAsync(
            dbContext,
            DocumentWorkflowInstanceId,
            DocumentWorkflowDefinitionId,
            businessUnitId,
            "document",
            "DOC-2026-0007",
            "Branch license renewal package",
            "active",
            regularUserId,
            DateTimeOffset.UtcNow.AddHours(-14));
        await EnsureWorkflowInstanceAsync(
            dbContext,
            KycWorkflowInstanceId,
            DocumentWorkflowDefinitionId,
            businessUnitId,
            "document",
            "DOC-2026-0011",
            "Corporate KYC refresh evidence",
            "active",
            regularUserId,
            DateTimeOffset.UtcNow.AddHours(-7));

        await EnsureWorkflowTaskAsync(
            dbContext,
            DocumentApprovalTaskId,
            DocumentWorkflowInstanceId,
            assignedToUserId: adminUserId,
            assignedToTeamId: null,
            "Checker approval for branch license package",
            "pending",
            "checker",
            DateTimeOffset.UtcNow.AddDays(1));
        await EnsureWorkflowTaskAsync(
            dbContext,
            KycReviewTaskId,
            KycWorkflowInstanceId,
            assignedToUserId: null,
            teamId,
            "Operations review for KYC evidence completeness",
            "in_progress",
            "operations",
            DateTimeOffset.UtcNow.AddDays(2));

        await EnsureEvidenceItemAsync(
            dbContext,
            AuditEvidenceItemId,
            businessUnitId,
            "document-tracking",
            "document",
            "DOC-2026-0007",
            "approval-evidence",
            "Branch license approval evidence",
            "Contains reviewer notes and source document references for the branch license renewal package.",
            adminUserId);
        await EnsureAttachmentReferenceAsync(
            dbContext,
            AuditAttachmentReferenceId,
            AuditEvidenceItemId,
            "branch-license-renewal.pdf",
            "application/pdf",
            "local-dev",
            "evidence/CORP/DOC-2026-0007/branch-license-renewal.pdf",
            248_000);
        await EnsureOperationalCommentAsync(
            dbContext,
            OperationalCommentId,
            businessUnitId,
            "document",
            "DOC-2026-0007",
            "Compliance requested checker approval before the renewal package is archived.",
            adminUserId);

        var auditLogId = Guid.Parse("14000000-0000-0000-0000-000000000001");
        var auditLogExists = await dbContext.AuditLogs.AnyAsync(log => log.Id == auditLogId);
        if (!auditLogExists)
        {
            dbContext.AuditLogs.Add(new AuditLog
            {
                Id = auditLogId,
                EventType = "WORKFLOW_TASK_ASSIGNED",
                ActorUserId = adminUserId,
                BusinessUnitId = businessUnitId,
                DetailsJson = """{"subjectType":"document","subjectId":"DOC-2026-0007","task":"checker-approval"}""",
                OccurredAt = DateTimeOffset.UtcNow.AddHours(-12)
            });
        }
    }

    private static async Task EnsureOrganizationUnitAsync(
        PlatformDbContext dbContext,
        Guid id,
        Guid businessUnitId,
        Guid? parentOrganizationUnitId,
        string code,
        string name,
        string type)
    {
        var unit = await dbContext.OrganizationUnits.SingleOrDefaultAsync(item =>
            item.BusinessUnitId == businessUnitId && item.Code == code);
        if (unit is null)
        {
            dbContext.OrganizationUnits.Add(new OrganizationUnit
            {
                Id = id,
                BusinessUnitId = businessUnitId,
                ParentOrganizationUnitId = parentOrganizationUnitId,
                Code = code,
                Name = name,
                Type = type
            });
        }
        else
        {
            unit.ParentOrganizationUnitId = parentOrganizationUnitId;
            unit.Name = name;
            unit.Type = type;
        }
    }

    private static async Task EnsureWorkflowDefinitionAsync(
        PlatformDbContext dbContext,
        Guid id,
        Guid businessUnitId,
        string workflowKey,
        string name,
        string description,
        string moduleKey,
        bool isEnabled,
        string definitionJson)
    {
        var definition = await dbContext.WorkflowDefinitions.SingleOrDefaultAsync(item =>
            item.BusinessUnitId == businessUnitId && item.WorkflowKey == workflowKey);
        if (definition is null)
        {
            dbContext.WorkflowDefinitions.Add(new WorkflowDefinition
            {
                Id = id,
                BusinessUnitId = businessUnitId,
                WorkflowKey = workflowKey,
                Name = name,
                Description = description,
                ModuleKey = moduleKey,
                IsEnabled = isEnabled,
                DefinitionJson = definitionJson
            });
        }
        else
        {
            definition.Name = name;
            definition.Description = description;
            definition.ModuleKey = moduleKey;
            definition.IsEnabled = isEnabled;
            definition.DefinitionJson = definitionJson;
        }
    }

    private static async Task EnsureWorkflowInstanceAsync(
        PlatformDbContext dbContext,
        Guid id,
        Guid workflowDefinitionId,
        Guid businessUnitId,
        string subjectType,
        string subjectId,
        string title,
        string status,
        Guid startedByUserId,
        DateTimeOffset startedAt)
    {
        var instance = await dbContext.WorkflowInstances.SingleOrDefaultAsync(item =>
            item.BusinessUnitId == businessUnitId && item.SubjectType == subjectType && item.SubjectId == subjectId);
        if (instance is null)
        {
            dbContext.WorkflowInstances.Add(new WorkflowInstance
            {
                Id = id,
                WorkflowDefinitionId = workflowDefinitionId,
                BusinessUnitId = businessUnitId,
                SubjectType = subjectType,
                SubjectId = subjectId,
                Title = title,
                Status = status,
                StartedByUserId = startedByUserId,
                StartedAt = startedAt
            });
        }
        else
        {
            instance.WorkflowDefinitionId = workflowDefinitionId;
            instance.Title = title;
            instance.Status = status;
            instance.StartedByUserId = startedByUserId;
            instance.StartedAt = startedAt;
        }
    }

    private static async Task EnsureWorkflowTaskAsync(
        PlatformDbContext dbContext,
        Guid id,
        Guid workflowInstanceId,
        Guid? assignedToUserId,
        Guid? assignedToTeamId,
        string title,
        string status,
        string requiredRole,
        DateTimeOffset dueAt)
    {
        var task = await dbContext.WorkflowTasks.SingleOrDefaultAsync(item => item.Id == id);
        if (task is null)
        {
            dbContext.WorkflowTasks.Add(new WorkflowTask
            {
                Id = id,
                WorkflowInstanceId = workflowInstanceId,
                AssignedToUserId = assignedToUserId,
                AssignedToTeamId = assignedToTeamId,
                Title = title,
                Status = status,
                RequiredRole = requiredRole,
                DueAt = dueAt
            });
        }
        else
        {
            task.WorkflowInstanceId = workflowInstanceId;
            task.AssignedToUserId = assignedToUserId;
            task.AssignedToTeamId = assignedToTeamId;
            task.Title = title;
            task.Status = status;
            task.RequiredRole = requiredRole;
            task.DueAt = dueAt;
        }
    }

    private static async Task EnsureEvidenceItemAsync(
        PlatformDbContext dbContext,
        Guid id,
        Guid businessUnitId,
        string sourceModuleKey,
        string subjectType,
        string subjectId,
        string evidenceType,
        string title,
        string description,
        Guid createdByUserId)
    {
        var evidence = await dbContext.EvidenceItems.SingleOrDefaultAsync(item => item.Id == id);
        if (evidence is null)
        {
            dbContext.EvidenceItems.Add(new EvidenceItem
            {
                Id = id,
                BusinessUnitId = businessUnitId,
                SourceModuleKey = sourceModuleKey,
                SubjectType = subjectType,
                SubjectId = subjectId,
                EvidenceType = evidenceType,
                Title = title,
                Description = description,
                CreatedByUserId = createdByUserId
            });
        }
        else
        {
            evidence.SourceModuleKey = sourceModuleKey;
            evidence.SubjectType = subjectType;
            evidence.SubjectId = subjectId;
            evidence.EvidenceType = evidenceType;
            evidence.Title = title;
            evidence.Description = description;
            evidence.CreatedByUserId = createdByUserId;
        }
    }

    private static async Task EnsureAttachmentReferenceAsync(
        PlatformDbContext dbContext,
        Guid id,
        Guid evidenceItemId,
        string fileName,
        string contentType,
        string storageProvider,
        string storageKey,
        long sizeBytes)
    {
        var attachment = await dbContext.AttachmentReferences.SingleOrDefaultAsync(item => item.Id == id);
        if (attachment is null)
        {
            dbContext.AttachmentReferences.Add(new AttachmentReference
            {
                Id = id,
                EvidenceItemId = evidenceItemId,
                FileName = fileName,
                ContentType = contentType,
                StorageProvider = storageProvider,
                StorageKey = storageKey,
                SizeBytes = sizeBytes
            });
        }
        else
        {
            attachment.FileName = fileName;
            attachment.ContentType = contentType;
            attachment.StorageProvider = storageProvider;
            attachment.StorageKey = storageKey;
            attachment.SizeBytes = sizeBytes;
        }
    }

    private static async Task EnsureOperationalCommentAsync(
        PlatformDbContext dbContext,
        Guid id,
        Guid businessUnitId,
        string subjectType,
        string subjectId,
        string body,
        Guid authorUserId)
    {
        var comment = await dbContext.OperationalComments.SingleOrDefaultAsync(item => item.Id == id);
        if (comment is null)
        {
            dbContext.OperationalComments.Add(new OperationalComment
            {
                Id = id,
                BusinessUnitId = businessUnitId,
                SubjectType = subjectType,
                SubjectId = subjectId,
                Body = body,
                AuthorUserId = authorUserId
            });
        }
        else
        {
            comment.SubjectType = subjectType;
            comment.SubjectId = subjectId;
            comment.Body = body;
            comment.AuthorUserId = authorUserId;
        }
    }

    private static async Task<AppCatalogItem> EnsureProcurementCatalogItemAsync(
        PlatformDbContext dbContext,
        MiniAppSeedOptions seedOptions)
    {
        var app = await dbContext.AppCatalogItems.SingleOrDefaultAsync(item => item.Slug == "procurement");
        if (app is null)
        {
            app = new AppCatalogItem
            {
                Id = ProcurementAppId,
                Slug = "procurement",
                Name = "Procurement",
                Description = "Manage purchase requests, maker-checker approvals, and procurement control queues.",
                Publisher = "Backoffice Platform",
                Category = "Backoffice Operations",
                Version = "1.0.0",
                ManifestUrl = seedOptions.ManifestUrl,
                RemoteEntryUrl = seedOptions.RemoteEntryUrl,
                ModuleScope = seedOptions.ModuleScope,
                ExposedModule = seedOptions.ExposedModule,
                IsEnabled = true
            };

            dbContext.AppCatalogItems.Add(app);
        }
        else
        {
            app.Name = "Procurement";
            app.Description = "Manage purchase requests, maker-checker approvals, and procurement control queues.";
            app.Publisher = "Backoffice Platform";
            app.Category = "Backoffice Operations";
            app.Version = "1.0.0";
            app.ManifestUrl = seedOptions.ManifestUrl;
            app.RemoteEntryUrl = seedOptions.RemoteEntryUrl;
            app.ModuleScope = seedOptions.ModuleScope;
            app.ExposedModule = seedOptions.ExposedModule;
            app.IsEnabled = true;
        }

        await dbContext.SaveChangesAsync();
        return app;
    }

    private static async Task<AppCatalogItem> EnsureDocumentTrackingCatalogItemAsync(
        PlatformDbContext dbContext,
        MiniAppSeedOptions seedOptions)
    {
        var app = await dbContext.AppCatalogItems.SingleOrDefaultAsync(item => item.Slug == "document-tracking");
        if (app is null)
        {
            app = new AppCatalogItem
            {
                Id = DocumentTrackingAppId,
                Slug = "document-tracking",
                Name = "Document Tracking",
                Description = "Track regulated documents across branches, departments, SLA risk, review, and archive.",
                Publisher = "Backoffice Platform",
                Category = "Documents",
                Version = "1.0.0",
                ManifestUrl = seedOptions.ManifestUrl,
                RemoteEntryUrl = seedOptions.RemoteEntryUrl,
                ModuleScope = seedOptions.ModuleScope,
                ExposedModule = seedOptions.ExposedModule,
                IsEnabled = true
            };

            dbContext.AppCatalogItems.Add(app);
        }
        else
        {
            app.Name = "Document Tracking";
            app.Description = "Track regulated documents across branches, departments, SLA risk, review, and archive.";
            app.Publisher = "Backoffice Platform";
            app.Category = "Documents";
            app.Version = "1.0.0";
            app.ManifestUrl = seedOptions.ManifestUrl;
            app.RemoteEntryUrl = seedOptions.RemoteEntryUrl;
            app.ModuleScope = seedOptions.ModuleScope;
            app.ExposedModule = seedOptions.ExposedModule;
            app.IsEnabled = true;
        }

        await dbContext.SaveChangesAsync();
        return app;
    }

    private static async Task EnsureFutureOperationsModuleCatalogAsync(PlatformDbContext dbContext)
    {
        await EnsureFutureCatalogItemAsync(
            dbContext,
            WorkflowBuilderAppId,
            "workflow-builder",
            "Workflow Builder",
            "Create maker-checker approvals, document routing, exception handling, SLA queues, and escalation flows.",
            "Workflow",
            "./WorkflowBuilderApp");
        await EnsureFutureCatalogItemAsync(
            dbContext,
            ComplianceVaultAppId,
            "audit-compliance-vault",
            "Audit & Compliance Vault",
            "Store evidence, approvals, comments, attachments, immutable logs, and exportable audit packs.",
            "Compliance",
            "./ComplianceVaultApp");
        await EnsureFutureCatalogItemAsync(
            dbContext,
            CaseManagementAppId,
            "case-management",
            "Case Management",
            "Handle operational issues, compliance exceptions, failed payments, and customer-service requests.",
            "Cases",
            "./CaseManagementApp");
        await EnsureFutureCatalogItemAsync(
            dbContext,
            RemittanceOpsAppId,
            "remittance-ops",
            "Remittance Ops",
            "Track remittance lifecycle, duplicates, failed callbacks, settlement mismatches, and reconciliation queues.",
            "Payments",
            "./RemittanceOpsApp");
        await EnsureFutureCatalogItemAsync(
            dbContext,
            ConnectorMarketplaceAppId,
            "connector-marketplace",
            "Connector Marketplace",
            "Configure connector stubs for SAP, Oracle, core banking, email, SFTP, and payment gateways.",
            "Connectors",
            "./ConnectorMarketplaceApp");
    }

    private static async Task EnsureFutureCatalogItemAsync(
        PlatformDbContext dbContext,
        Guid appId,
        string slug,
        string name,
        string description,
        string category,
        string exposedModule)
    {
        var app = await dbContext.AppCatalogItems.SingleOrDefaultAsync(item => item.Slug == slug);
        if (app is null)
        {
            dbContext.AppCatalogItems.Add(new AppCatalogItem
            {
                Id = appId,
                Slug = slug,
                Name = name,
                Description = description,
                Publisher = "Backoffice Platform",
                Category = category,
                Version = "0.1.0",
                ManifestUrl = $"platform://planned/{slug}/manifest",
                RemoteEntryUrl = $"platform://planned/{slug}/remoteEntry.js",
                ModuleScope = slug.Replace("-", string.Empty),
                ExposedModule = exposedModule,
                IsEnabled = false
            });

            return;
        }

        app.Name = name;
        app.Description = description;
        app.Publisher = "Backoffice Platform";
        app.Category = category;
        app.Version = "0.1.0";
        app.ManifestUrl = $"platform://planned/{slug}/manifest";
        app.RemoteEntryUrl = $"platform://planned/{slug}/remoteEntry.js";
        app.ModuleScope = slug.Replace("-", string.Empty);
        app.ExposedModule = exposedModule;
        app.IsEnabled = false;
    }

    private static async Task EnsureProcurementLocalAvailabilityAsync(
        PlatformDbContext dbContext,
        AppCatalogItem app,
        MiniAppSeedOptions seedOptions)
    {
        await EnsureInstalledForBusinessUnitAsync(
            dbContext,
            ProcurementInstallationId,
            app,
            "Procurement",
            "1.0.0");
        await EnsureAllowedOriginsAsync(dbContext, app.Id, seedOptions.AllowedOrigins);
        await EnsureAppPermissionsAsync(
            dbContext,
            app.Id,
            app.Slug,
            ["procurement.view", "procurement.create_request", "procurement.approve_request"]);
        await EnsureRemoteWidgetAsync(
            dbContext,
            app.Id,
            Guid.Parse("09000000-0000-0000-0000-000000000120"),
            "pending-approvals",
            "Pending approvals",
            "Purchase requests waiting for approval.",
            seedOptions.RemoteEntryUrl,
            seedOptions.ModuleScope,
            "./widgets/PendingApprovals",
            "procurement.approve_request",
            defaultWidth: 4,
            defaultHeight: 3,
            requiredAppKeys: ["procurement"]);
        await EnsureRemoteWidgetAsync(
            dbContext,
            app.Id,
            Guid.Parse("09000000-0000-0000-0000-000000000130"),
            "my-purchase-requests",
            "My purchase requests",
            "Purchase requests created by the current user.",
            seedOptions.RemoteEntryUrl,
            seedOptions.ModuleScope,
            "./widgets/MyPurchaseRequests",
            "procurement.view",
            defaultWidth: 4,
            defaultHeight: 3,
            requiredAppKeys: ["procurement"]);
        await EnsureRemoteWidgetAsync(
            dbContext,
            app.Id,
            ProcurementRequestStatusWidgetId,
            "procurement-request-status",
            "Procurement request status",
            "Counts purchase requests by workflow status.",
            seedOptions.RemoteEntryUrl,
            seedOptions.ModuleScope,
            "./widgets/RequestStatus",
            "procurement.view",
            defaultWidth: 4,
            defaultHeight: 3,
            requiredAppKeys: ["procurement"]);
        await EnsureRemoteWidgetAsync(
            dbContext,
            app.Id,
            ProcurementSpendTrendWidgetId,
            "procurement-spend-trend",
            "Procurement spend trend",
            "Recent monthly purchase request value trend.",
            seedOptions.RemoteEntryUrl,
            seedOptions.ModuleScope,
            "./widgets/SpendTrend",
            "procurement.view",
            defaultWidth: 4,
            defaultHeight: 3,
            requiredAppKeys: ["procurement"]);
    }

    private static async Task EnsureDocumentTrackingLocalAvailabilityAsync(
        PlatformDbContext dbContext,
        AppCatalogItem app,
        MiniAppSeedOptions seedOptions)
    {
        await EnsureInstalledForBusinessUnitAsync(
            dbContext,
            DocumentTrackingInstallationId,
            app,
            "Document Tracking",
            "1.0.0");
        await EnsureAllowedOriginsAsync(dbContext, app.Id, seedOptions.AllowedOrigins);
        await EnsureAppPermissionsAsync(
            dbContext,
            app.Id,
            app.Slug,
            ["document_tracking.view", "document_tracking.create_document", "document_tracking.update_document"]);
        await EnsureRemoteWidgetAsync(
            dbContext,
            app.Id,
            DocumentStatusSummaryWidgetId,
            "document-status-summary",
            "Document status summary",
            "Counts documents by workflow status.",
            seedOptions.RemoteEntryUrl,
            seedOptions.ModuleScope,
            "./widgets/DocumentStatusSummary",
            "document_tracking.view",
            defaultWidth: 4,
            defaultHeight: 3,
            requiredAppKeys: ["document-tracking"]);
        await EnsureRemoteWidgetAsync(
            dbContext,
            app.Id,
            DocumentAgingWidgetId,
            "document-aging",
            "Document aging",
            "Open documents grouped by age since receipt.",
            seedOptions.RemoteEntryUrl,
            seedOptions.ModuleScope,
            "./widgets/DocumentAging",
            "document_tracking.view",
            defaultWidth: 4,
            defaultHeight: 3,
            requiredAppKeys: ["document-tracking"]);
    }

    private static async Task EnsureInstalledForBusinessUnitAsync(
        PlatformDbContext dbContext,
        Guid installationId,
        AppCatalogItem app,
        string appName,
        string appVersion)
    {
        var installation = await dbContext.AppInstallations.SingleOrDefaultAsync(item =>
            item.AppCatalogItemId == app.Id
            && item.BusinessUnitId == BusinessUnitId);
        if (installation is null)
        {
            installation = new AppInstallation
            {
                Id = installationId,
                AppCatalogItemId = app.Id,
                BusinessUnitId = BusinessUnitId,
                InstalledByUserId = AdminUserId,
                AppKey = app.Slug,
                AppName = appName,
                AppVersion = appVersion,
                LaunchUrl = ResolveLaunchUrl(app.RemoteEntryUrl),
                Status = AppInstallationStatuses.Installed,
                InstalledAt = DateTimeOffset.UtcNow
            };

            dbContext.AppInstallations.Add(installation);
        }
        else
        {
            installation.InstalledByUserId = AdminUserId;
            installation.AppKey = app.Slug;
            installation.AppName = appName;
            installation.AppVersion = appVersion;
            installation.LaunchUrl = ResolveLaunchUrl(app.RemoteEntryUrl);
            installation.Status = AppInstallationStatuses.Installed;
        }

        var hasBusinessUnitScope = await dbContext.AppVisibilityScopes.AnyAsync(scope =>
            scope.AppInstallationId == installation.Id
            && scope.ScopeType == AppVisibilityScopeTypes.BusinessUnit
            && scope.ScopeId == BusinessUnitId);
        if (!hasBusinessUnitScope)
        {
            dbContext.AppVisibilityScopes.Add(new AppVisibilityScope
            {
                Id = Guid.NewGuid(),
                AppInstallationId = installation.Id,
                ScopeType = AppVisibilityScopeTypes.BusinessUnit,
                ScopeId = BusinessUnitId
            });
        }
    }

    private static string ResolveLaunchUrl(string remoteEntryUrl)
    {
        if (Uri.TryCreate(remoteEntryUrl, UriKind.Absolute, out var remoteEntryUri)
            && (string.Equals(remoteEntryUri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase)
                || string.Equals(remoteEntryUri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)))
        {
            return remoteEntryUri.GetLeftPart(UriPartial.Authority);
        }

        return remoteEntryUrl;
    }

    private static async Task EnsureAllowedOriginsAsync(
        PlatformDbContext dbContext,
        Guid appId,
        IReadOnlyCollection<string> origins)
    {
        var existingOrigins = await dbContext.AppAllowedOrigins
            .Where(origin => origin.AppCatalogItemId == appId)
            .Select(origin => origin.Origin)
            .ToArrayAsync();
        var existingOriginSet = existingOrigins.ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var origin in origins.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (existingOriginSet.Contains(origin))
            {
                continue;
            }

            dbContext.AppAllowedOrigins.Add(new AppAllowedOrigin
            {
                Id = Guid.NewGuid(),
                AppCatalogItemId = appId,
                Origin = origin
            });
        }
    }

    private static async Task EnsureAppPermissionsAsync(
        PlatformDbContext dbContext,
        Guid appId,
        string appKey,
        IReadOnlyCollection<string> permissionKeys)
    {
        var existingPermissionKeys = await dbContext.AppPermissions
            .Where(permission => permission.AppCatalogItemId == appId)
            .Select(permission => permission.PermissionKey)
            .ToArrayAsync();
        var existingPermissionKeySet = existingPermissionKeys.ToHashSet(StringComparer.Ordinal);

        foreach (var permissionKey in permissionKeys.Distinct(StringComparer.Ordinal))
        {
            if (existingPermissionKeySet.Contains(permissionKey))
            {
                continue;
            }

            dbContext.AppPermissions.Add(new AppPermission
            {
                Id = Guid.NewGuid(),
                AppCatalogItemId = appId,
                AppKey = appKey,
                PermissionKey = permissionKey
            });
        }
    }

    private static async Task EnsureRemoteWidgetAsync(
        PlatformDbContext dbContext,
        Guid appId,
        Guid widgetId,
        string widgetKey,
        string name,
        string description,
        string remoteEntryUrl,
        string moduleScope,
        string exposedModule,
        string requiredPermission,
        int defaultWidth,
        int defaultHeight,
        IReadOnlyCollection<string> requiredAppKeys)
    {
        var widget = await dbContext.Widgets
            .Include(item => item.Dependencies)
            .SingleOrDefaultAsync(item =>
                item.AppCatalogItemId == appId
                && item.WidgetKey == widgetKey);
        if (widget is null)
        {
            widget = new Widget
            {
                Id = widgetId,
                AppCatalogItemId = appId,
                WidgetKey = widgetKey,
                Name = name,
                Description = description,
                RemoteEntryUrl = remoteEntryUrl,
                ModuleScope = moduleScope,
                ExposedModule = exposedModule,
                DefaultWidth = defaultWidth,
                DefaultHeight = defaultHeight,
                ConfigSchema = "{}",
                RequiredPermission = requiredPermission,
                Status = WidgetStatuses.Active
            };

            dbContext.Widgets.Add(widget);
        }
        else
        {
            widget.Name = name;
            widget.Description = description;
            widget.RemoteEntryUrl = remoteEntryUrl;
            widget.ModuleScope = moduleScope;
            widget.ExposedModule = exposedModule;
            widget.DefaultWidth = defaultWidth;
            widget.DefaultHeight = defaultHeight;
            widget.ConfigSchema = "{}";
            widget.RequiredPermission = requiredPermission;
            widget.Status = WidgetStatuses.Active;
        }

        SyncWidgetDependencies(dbContext, widget, requiredAppKeys);
    }

    private static void SyncWidgetDependencies(
        PlatformDbContext dbContext,
        Widget widget,
        IReadOnlyCollection<string> requiredAppKeys)
    {
        var requiredAppKeySet = requiredAppKeys.ToHashSet(StringComparer.Ordinal);
        var staleDependencies = widget.Dependencies
            .Where(dependency => !requiredAppKeySet.Contains(dependency.RequiredAppKey))
            .ToArray();

        foreach (var staleDependency in staleDependencies)
        {
            dbContext.WidgetAppDependencies.Remove(staleDependency);
        }

        var existingAppKeys = widget.Dependencies
            .Select(dependency => dependency.RequiredAppKey)
            .ToHashSet(StringComparer.Ordinal);
        foreach (var requiredAppKey in requiredAppKeys)
        {
            if (existingAppKeys.Contains(requiredAppKey))
            {
                continue;
            }

            dbContext.WidgetAppDependencies.Add(new WidgetAppDependency
            {
                Id = Guid.NewGuid(),
                WidgetId = widget.Id,
                RequiredAppKey = requiredAppKey
            });
        }
    }

    private static async Task EnsurePlatformWidgetCatalogAsync(PlatformDbContext dbContext)
    {
        var app = await dbContext.AppCatalogItems
            .SingleOrDefaultAsync(item => item.Slug == PlatformWidgetConstants.PlatformAppKey);
        if (app is null)
        {
            app = new AppCatalogItem
            {
                Id = PlatformWidgetConstants.PlatformAppId,
                Slug = PlatformWidgetConstants.PlatformAppKey,
                Name = "Platform",
                Description = "Platform-owned workspace tools and insights.",
                Publisher = "Backoffice Platform",
                Category = "Platform",
                Version = "1.0.0",
                ManifestUrl = "platform://local/manifest",
                RemoteEntryUrl = PlatformWidgetConstants.PlatformInsightsRemoteEntryUrl,
                ModuleScope = PlatformWidgetConstants.PlatformInsightsModuleScope,
                ExposedModule = "./App",
                IsEnabled = true
            };

            dbContext.AppCatalogItems.Add(app);
        }
        else
        {
            app.Name = "Platform";
            app.Description = "Platform-owned workspace tools and insights.";
            app.Publisher = "Backoffice Platform";
            app.Category = "Platform";
            app.Version = "1.0.0";
            app.ManifestUrl = "platform://local/manifest";
            app.RemoteEntryUrl = PlatformWidgetConstants.PlatformInsightsRemoteEntryUrl;
            app.ModuleScope = PlatformWidgetConstants.PlatformInsightsModuleScope;
            app.ExposedModule = "./App";
            app.IsEnabled = true;
        }

        await dbContext.SaveChangesAsync();

        var permissionExists = await dbContext.AppPermissions.AnyAsync(permission =>
            permission.AppCatalogItemId == app.Id
            && permission.PermissionKey == PlatformPermissions.AccessPlatform);
        if (!permissionExists)
        {
            dbContext.AppPermissions.Add(new AppPermission
            {
                Id = Guid.Parse("08000000-0000-0000-0000-000000000000"),
                AppCatalogItemId = app.Id,
                AppKey = PlatformWidgetConstants.PlatformAppKey,
                PermissionKey = PlatformPermissions.AccessPlatform
            });
        }

        await EnsurePlatformWidgetAsync(
            dbContext,
            app.Id,
            PlatformWidgetConstants.PlatformInsightsWidgetId,
            PlatformWidgetConstants.PlatformInsightsWidgetKey,
            "Insights",
            "Summary metrics for apps, workspaces, sharing, and widget availability.",
            PlatformWidgetConstants.PlatformInsightsExposedModule,
            defaultWidth: 4,
            defaultHeight: 3);
        await EnsurePlatformWidgetAsync(
            dbContext,
            app.Id,
            PlatformWidgetConstants.PlatformNotificationsWidgetId,
            PlatformWidgetConstants.PlatformNotificationsWidgetKey,
            "Notifications",
            "Latest platform, workspace, and backoffice notifications.",
            PlatformWidgetConstants.PlatformNotificationsExposedModule,
            defaultWidth: 4,
            defaultHeight: 3);
        await EnsurePlatformWidgetAsync(
            dbContext,
            app.Id,
            PlatformWidgetConstants.PlatformRecentActivityWidgetId,
            PlatformWidgetConstants.PlatformRecentActivityWidgetKey,
            "Recent Activity",
            "Recent workspace and installed app activity.",
            PlatformWidgetConstants.PlatformRecentActivityExposedModule,
            defaultWidth: 4,
            defaultHeight: 3);
        await EnsurePlatformWidgetAsync(
            dbContext,
            app.Id,
            PlatformWidgetConstants.PlatformWorkspaceShortcutsWidgetId,
            PlatformWidgetConstants.PlatformWorkspaceShortcutsWidgetKey,
            "Workspace Shortcuts",
            "Quick links to saved workspaces and the workspace builder.",
            PlatformWidgetConstants.PlatformWorkspaceShortcutsExposedModule,
            defaultWidth: 4,
            defaultHeight: 3);
    }

    private static async Task EnsurePlatformWidgetAsync(
        PlatformDbContext dbContext,
        Guid appId,
        Guid widgetId,
        string widgetKey,
        string name,
        string description,
        string exposedModule,
        int defaultWidth,
        int defaultHeight)
    {
        var widget = await dbContext.Widgets.SingleOrDefaultAsync(item =>
            item.AppCatalogItemId == appId
            && item.WidgetKey == widgetKey);
        if (widget is null)
        {
            dbContext.Widgets.Add(new Widget
            {
                Id = widgetId,
                AppCatalogItemId = appId,
                WidgetKey = widgetKey,
                Name = name,
                Description = description,
                RemoteEntryUrl = PlatformWidgetConstants.PlatformInsightsRemoteEntryUrl,
                ModuleScope = PlatformWidgetConstants.PlatformInsightsModuleScope,
                ExposedModule = exposedModule,
                DefaultWidth = defaultWidth,
                DefaultHeight = defaultHeight,
                ConfigSchema = "{}",
                RequiredPermission = PlatformPermissions.AccessPlatform,
                Status = WidgetStatuses.Active
            });
        }
        else
        {
            widget.Name = name;
            widget.Description = description;
            widget.RemoteEntryUrl = PlatformWidgetConstants.PlatformInsightsRemoteEntryUrl;
            widget.ModuleScope = PlatformWidgetConstants.PlatformInsightsModuleScope;
            widget.ExposedModule = exposedModule;
            widget.DefaultWidth = defaultWidth;
            widget.DefaultHeight = defaultHeight;
            widget.ConfigSchema = "{}";
            widget.RequiredPermission = PlatformPermissions.AccessPlatform;
            widget.Status = WidgetStatuses.Active;
        }
    }

    private static bool IsPoc(this IHostEnvironment environment) =>
        string.Equals(environment.EnvironmentName, "Poc", StringComparison.OrdinalIgnoreCase);

    private static bool IsSqlite(this DatabaseFacade database) =>
        string.Equals(database.ProviderName, "Microsoft.EntityFrameworkCore.Sqlite", StringComparison.Ordinal);

    private sealed record PlatformSeedOptions(
        bool SeedProcurement,
        bool SeedDocumentTracking,
        MiniAppSeedOptions Procurement,
        MiniAppSeedOptions DocumentTracking)
    {
        public static PlatformSeedOptions LocalDefaults { get; } = new(
            SeedProcurement: true,
            SeedDocumentTracking: true,
            Procurement: new MiniAppSeedOptions(
                ManifestUrl: "http://localhost:54319/.well-known/miniapp-manifest.json",
                RemoteEntryUrl: "http://127.0.0.1:5174/remoteEntry.js",
                ModuleScope: "procurement",
                ExposedModule: "./App",
                AllowedOrigins: ["http://127.0.0.1:5174", "http://localhost:5174"]),
            DocumentTracking: new MiniAppSeedOptions(
                ManifestUrl: "http://localhost:54321/.well-known/miniapp-manifest.json",
                RemoteEntryUrl: "http://127.0.0.1:5175/remoteEntry.js",
                ModuleScope: "documentTracking",
                ExposedModule: "./DocumentTrackingApp",
                AllowedOrigins: ["http://127.0.0.1:5175", "http://localhost:5175"]));

        public static PlatformSeedOptions FromConfiguration(IConfiguration configuration)
        {
            var defaults = LocalDefaults;
            return new PlatformSeedOptions(
                SeedProcurement: GetBoolean(configuration, "AppRegistry:SeedProcurement", defaults.SeedProcurement),
                SeedDocumentTracking: GetBoolean(
                    configuration,
                    "AppRegistry:SeedDocumentTracking",
                    defaults.SeedDocumentTracking),
                Procurement: MiniAppSeedOptions.FromConfiguration(
                    configuration,
                    "AppRegistry:Procurement",
                    defaults.Procurement),
                DocumentTracking: MiniAppSeedOptions.FromConfiguration(
                    configuration,
                    "AppRegistry:DocumentTracking",
                    defaults.DocumentTracking));
        }

        private static bool GetBoolean(IConfiguration configuration, string key, bool defaultValue) =>
            bool.TryParse(configuration[key], out var value)
                ? value
                : defaultValue;
    }

    private sealed record MiniAppSeedOptions(
        string ManifestUrl,
        string RemoteEntryUrl,
        string ModuleScope,
        string ExposedModule,
        IReadOnlyCollection<string> AllowedOrigins)
    {
        public static MiniAppSeedOptions FromConfiguration(
            IConfiguration configuration,
            string sectionName,
            MiniAppSeedOptions defaults)
        {
            var remoteEntryUrl = GetString(configuration, $"{sectionName}:RemoteEntryUrl", defaults.RemoteEntryUrl);
            var allowedOrigins = configuration.GetSection($"{sectionName}:AllowedOrigins").Get<string[]>();
            return new MiniAppSeedOptions(
                ManifestUrl: GetString(configuration, $"{sectionName}:ManifestUrl", defaults.ManifestUrl),
                RemoteEntryUrl: remoteEntryUrl,
                ModuleScope: GetString(configuration, $"{sectionName}:ModuleScope", defaults.ModuleScope),
                ExposedModule: GetString(configuration, $"{sectionName}:ExposedModule", defaults.ExposedModule),
                AllowedOrigins: allowedOrigins is { Length: > 0 }
                    ? allowedOrigins
                    : InferAllowedOrigins(remoteEntryUrl, defaults.AllowedOrigins));
        }

        private static string GetString(IConfiguration configuration, string key, string defaultValue) =>
            string.IsNullOrWhiteSpace(configuration[key])
                ? defaultValue
                : configuration[key]!;

        private static IReadOnlyCollection<string> InferAllowedOrigins(
            string remoteEntryUrl,
            IReadOnlyCollection<string> defaults)
        {
            if (!Uri.TryCreate(remoteEntryUrl, UriKind.Absolute, out var uri))
            {
                return defaults;
            }

            return [uri.GetLeftPart(UriPartial.Authority)];
        }
    }
}
