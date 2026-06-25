import { useCallback, useEffect, useId, useMemo, useRef, useState, type ChangeEvent, type FormEvent } from "react";
import { useOutletContext } from "react-router-dom";
import { AppGlyph } from "../components/AppVisual";
import { Icon } from "../components/Icon";
import type { ShellOutletContext } from "../components/ShellLayout";
import { Button, PageHeader, SearchField, StateMessage, StatusBadge, Surface } from "../components/ui";
import {
  getAdminApps,
  getAdminTenants,
  getCurrentUser,
  getTenantAnnouncement,
  getTenantApps,
  getTenantBranding,
  getTenantWorkflows,
  getTenantWidgets,
  installAdminApp,
  updateTenantAnnouncement,
  updateTenantAppAvailability,
  updateTenantBranding,
  updateTenantWidgetAvailability,
  type AdminAppCatalogItem,
  type CurrentUserContext,
  type TenantAnnouncement,
  type TenantAnnouncementRequest,
  type TenantAppAvailability,
  type TenantBrandingSettings,
  type TenantBrandingSettingsRequest,
  type TenantSummary,
  type TenantWidgetAvailability,
  type WorkflowDefinitionSummary
} from "../lib/platformApi";

const tabs = ["Mini-Apps", "Workflows", "Widgets", "Branding", "Announcement", "Roles", "Connectors"] as const;

type AdminTab = (typeof tabs)[number];
type LoadState = "idle" | "loading" | "ready" | "error";

export function AdminPage() {
  const { refreshTenantSettings } = useOutletContext<ShellOutletContext>();
  const [currentUser, setCurrentUser] = useState<CurrentUserContext | null>(null);
  const [tenants, setTenants] = useState<TenantSummary[]>([]);
  const [selectedTenantId, setSelectedTenantId] = useState("");
  const [activeTab, setActiveTab] = useState<AdminTab>("Mini-Apps");
  const [catalogApps, setCatalogApps] = useState<AdminAppCatalogItem[]>([]);
  const [tenantApps, setTenantApps] = useState<TenantAppAvailability[]>([]);
  const [tenantWidgets, setTenantWidgets] = useState<TenantWidgetAvailability[]>([]);
  const [tenantWorkflows, setTenantWorkflows] = useState<WorkflowDefinitionSummary[]>([]);
  const [branding, setBranding] = useState<TenantBrandingSettings | null>(null);
  const [announcement, setAnnouncement] = useState<TenantAnnouncement | null>(null);
  const [loadState, setLoadState] = useState<LoadState>("idle");
  const [errorMessage, setErrorMessage] = useState("");
  const [successMessage, setSuccessMessage] = useState("");
  const [busyKey, setBusyKey] = useState<string | null>(null);

  const canManageTenants = useMemo(
    () =>
      currentUser?.permissions.includes("platform.manage_tenant")
      || currentUser?.roles.some((role) => role.toLowerCase() === "admin")
      || false,
    [currentUser]
  );
  const isPlatformAdmin = currentUser?.roles.some((role) => role.toLowerCase() === "admin") ?? false;
  const selectedTenant = tenants.find((tenant) => tenant.id === selectedTenantId);

  useEffect(() => {
    const abortController = new AbortController();

    setLoadState("loading");
    Promise.all([
      getCurrentUser(abortController.signal),
      getAdminTenants(abortController.signal)
    ])
      .then(([user, tenantList]) => {
        setCurrentUser(user);
        setTenants(tenantList);
        setSelectedTenantId(tenantList[0]?.id ?? "");
        setErrorMessage("");
      })
      .catch((error: unknown) => {
        if (!abortController.signal.aborted) {
          setLoadState("error");
          setErrorMessage(toErrorMessage(error, "Unable to load tenant admin context."));
        }
      });

    return () => abortController.abort();
  }, []);

  const refreshTenantData = useCallback(
    async (businessUnitId: string, signal?: AbortSignal) => {
      if (!businessUnitId) {
        return;
      }

      setLoadState("loading");
      const [apps, workflows, widgets, brandingSettings, announcementSettings, adminCatalog] = await Promise.all([
        getTenantApps(businessUnitId, signal),
        getTenantWorkflows(businessUnitId, signal),
        getTenantWidgets(businessUnitId, signal),
        getTenantBranding(businessUnitId, signal),
        getTenantAnnouncement(businessUnitId, signal),
        isPlatformAdmin ? getAdminApps(businessUnitId, signal) : Promise.resolve([])
      ]);

      setTenantApps(apps);
      setTenantWorkflows(workflows);
      setTenantWidgets(widgets);
      setBranding(brandingSettings);
      setAnnouncement(announcementSettings);
      setCatalogApps(adminCatalog);
      setErrorMessage("");
      setLoadState("ready");
    },
    [isPlatformAdmin]
  );

  useEffect(() => {
    if (!selectedTenantId || !canManageTenants) {
      if (currentUser) {
        setLoadState("ready");
      }
      return;
    }

    const abortController = new AbortController();
    refreshTenantData(selectedTenantId, abortController.signal).catch((error: unknown) => {
      if (!abortController.signal.aborted) {
        setLoadState("error");
        setErrorMessage(toErrorMessage(error, "Unable to load tenant settings."));
      }
    });

    return () => abortController.abort();
  }, [canManageTenants, currentUser, refreshTenantData, selectedTenantId]);

  const handleTenantChange = useCallback((event: ChangeEvent<HTMLSelectElement>) => {
    setSelectedTenantId(event.target.value);
    setSuccessMessage("");
    setErrorMessage("");
  }, []);

  const handleInstall = useCallback(
    async (appId: string) => {
      if (!selectedTenantId) {
        return;
      }

      setBusyKey(`install:${appId}`);
      setErrorMessage("");
      setSuccessMessage("");

      try {
        const installation = await installAdminApp(appId, selectedTenantId);
        await refreshTenantData(selectedTenantId);
        setSuccessMessage(`${installation.appName} is installed for ${selectedTenant?.name ?? "the tenant"}.`);
      } catch (error: unknown) {
        setErrorMessage(toErrorMessage(error, "Unable to install app for this tenant."));
      } finally {
        setBusyKey(null);
      }
    },
    [refreshTenantData, selectedTenant?.name, selectedTenantId]
  );

  const handleToggleApp = useCallback(
    async (app: TenantAppAvailability, isEnabled: boolean) => {
      if (!selectedTenantId) {
        return;
      }

      setBusyKey(`app:${app.appId}`);
      setErrorMessage("");
      setSuccessMessage("");

      try {
        const updated = await updateTenantAppAvailability(selectedTenantId, app.appId, isEnabled);
        setTenantApps((currentApps) =>
          currentApps.map((currentApp) => (currentApp.appId === updated.appId ? updated : currentApp))
        );
        setSuccessMessage(`${app.name} is ${isEnabled ? "enabled" : "disabled"} for ${selectedTenant?.name}.`);
      } catch (error: unknown) {
        setErrorMessage(toErrorMessage(error, `Unable to update ${app.name}.`));
      } finally {
        setBusyKey(null);
      }
    },
    [selectedTenant?.name, selectedTenantId]
  );

  const handleToggleWidget = useCallback(
    async (widget: TenantWidgetAvailability, isEnabled: boolean) => {
      if (!selectedTenantId) {
        return;
      }

      setBusyKey(`widget:${widget.widgetId}`);
      setErrorMessage("");
      setSuccessMessage("");

      try {
        const updated = await updateTenantWidgetAvailability(selectedTenantId, widget.widgetId, isEnabled);
        setTenantWidgets((currentWidgets) =>
          currentWidgets.map((currentWidget) =>
            currentWidget.widgetId === updated.widgetId ? updated : currentWidget
          )
        );
        setSuccessMessage(
          `${widget.name} is ${isEnabled ? "enabled" : "disabled"} for ${selectedTenant?.name}.`
        );
      } catch (error: unknown) {
        setErrorMessage(toErrorMessage(error, `Unable to update ${widget.name}.`));
      } finally {
        setBusyKey(null);
      }
    },
    [selectedTenant?.name, selectedTenantId]
  );

  const handleSaveBranding = useCallback(
    async (request: TenantBrandingSettingsRequest) => {
      if (!selectedTenantId) {
        return;
      }

      setBusyKey("branding");
      setErrorMessage("");
      setSuccessMessage("");

      try {
        const updated = await updateTenantBranding(selectedTenantId, request);
        setBranding(updated);
        await refreshTenantSettings();
        setSuccessMessage("Tenant branding was saved.");
      } catch (error: unknown) {
        setErrorMessage(toErrorMessage(error, "Unable to save tenant branding."));
      } finally {
        setBusyKey(null);
      }
    },
    [refreshTenantSettings, selectedTenantId]
  );

  const handleSaveAnnouncement = useCallback(
    async (request: TenantAnnouncementRequest) => {
      if (!selectedTenantId) {
        return;
      }

      setBusyKey("announcement");
      setErrorMessage("");
      setSuccessMessage("");

      try {
        const updated = await updateTenantAnnouncement(selectedTenantId, request);
        setAnnouncement(updated);
        await refreshTenantSettings();
        setSuccessMessage("Tenant announcement was saved.");
      } catch (error: unknown) {
        setErrorMessage(toErrorMessage(error, "Unable to save tenant announcement."));
      } finally {
        setBusyKey(null);
      }
    },
    [refreshTenantSettings, selectedTenantId]
  );

  const enabledAppCount = tenantApps.filter((app) => app.isEnabledForTenant).length;
  const enabledWidgetCount = tenantWidgets.filter((widget) => widget.isEnabledForTenant).length;

  return (
    <main className="saas-page admin-console-page tenant-admin-page">
      <PageHeader
        eyebrow="Tenant administration"
        title="Tenant Operations Control Center"
        description="Control fintech operations modules, workflows, widgets, tenant branding, announcements, roles, and connector readiness."
        actions={
          <label className="field saas-field admin-business-unit-select">
            <span>Tenant</span>
            <select value={selectedTenantId} onChange={handleTenantChange} disabled={tenants.length === 0}>
              {tenants.map((tenant) => (
                <option key={tenant.id} value={tenant.id}>
                  {tenant.name}
                </option>
              ))}
            </select>
          </label>
        }
      />

      {errorMessage ? <StateMessage variant="error">{errorMessage}</StateMessage> : null}
      {successMessage ? <StateMessage variant="success">{successMessage}</StateMessage> : null}

      {!currentUser && loadState === "loading" ? (
        <StateMessage title="Loading admin context" variant="loading">
          Checking your tenant administration scope.
        </StateMessage>
      ) : null}

      {currentUser && !canManageTenants ? (
        <StateMessage title="Tenant admin access required" variant="empty">
          {currentUser.displayName} is not assigned to manage tenant settings.
        </StateMessage>
      ) : null}

      {currentUser && canManageTenants && tenants.length === 0 ? (
        <StateMessage title="No manageable tenants" variant="empty">
          Your user has tenant management permission but no assigned business units.
        </StateMessage>
      ) : null}

      {currentUser && canManageTenants && selectedTenant ? (
        <>
          <Surface className="tenant-admin-summary">
            <div>
              <span>Tenant</span>
              <strong>{selectedTenant.name}</strong>
            </div>
            <div>
              <span>Mini-apps enabled</span>
              <strong>{loadState === "loading" && tenantApps.length === 0 ? "Loading" : enabledAppCount}</strong>
            </div>
            <div>
              <span>Widgets enabled</span>
              <strong>{loadState === "loading" && tenantWidgets.length === 0 ? "Loading" : enabledWidgetCount}</strong>
            </div>
          </Surface>

          <div className="tenant-admin-tabs" role="tablist" aria-label="Tenant admin sections">
            {tabs.map((tab) => (
              <button
                key={tab}
                className={activeTab === tab ? "active" : ""}
                type="button"
                onClick={() => setActiveTab(tab)}
              >
                {tab}
              </button>
            ))}
          </div>

          {activeTab === "Mini-Apps" ? (
            <MiniAppsSection
              apps={tenantApps}
              catalogApps={catalogApps}
              isPlatformAdmin={isPlatformAdmin}
              busyKey={busyKey}
              onInstall={handleInstall}
              onToggle={handleToggleApp}
            />
          ) : null}

          {activeTab === "Widgets" ? (
            <WidgetsSection
              busyKey={busyKey}
              widgets={tenantWidgets}
              onToggle={handleToggleWidget}
            />
          ) : null}

          {activeTab === "Workflows" ? (
            <WorkflowsSection workflows={tenantWorkflows} />
          ) : null}

          {activeTab === "Branding" && branding ? (
            <BrandingSection
              branding={branding}
              isSaving={busyKey === "branding"}
              onSave={handleSaveBranding}
            />
          ) : null}

          {activeTab === "Announcement" && announcement ? (
            <AnnouncementSection
              announcement={announcement}
              isSaving={busyKey === "announcement"}
              onSave={handleSaveAnnouncement}
            />
          ) : null}

          {activeTab === "Roles" ? (
            <StateMessage title="Role governance" variant="empty">
              Platform Admin, Tenant Admin, maker, checker, auditor, and operator roles will be managed here as the workflow engine matures.
            </StateMessage>
          ) : null}

          {activeTab === "Connectors" ? (
            <StateMessage title="Connector marketplace" variant="empty">
              SAP, Oracle, core banking, email, SFTP, and payment gateway connectors will be configured here after connector instances and secret storage are added.
            </StateMessage>
          ) : null}
        </>
      ) : null}
    </main>
  );
}

type MiniAppsSectionProps = {
  apps: TenantAppAvailability[];
  catalogApps: AdminAppCatalogItem[];
  isPlatformAdmin: boolean;
  busyKey: string | null;
  onInstall: (appId: string) => void;
  onToggle: (app: TenantAppAvailability, isEnabled: boolean) => void;
};

function MiniAppsSection({
  apps,
  catalogApps,
  isPlatformAdmin,
  busyKey,
  onInstall,
  onToggle
}: MiniAppsSectionProps) {
  const [searchTerm, setSearchTerm] = useState("");
  const catalogByAppId = useMemo(
    () => new Map(catalogApps.map((app) => [app.id, app])),
    [catalogApps]
  );
  const filteredApps = useMemo(() => {
    const normalizedSearch = searchTerm.trim().toLowerCase();
    if (!normalizedSearch) {
      return apps;
    }

    return apps.filter((app) =>
      [
        app.name,
        app.appKey,
        app.description,
        app.category,
        app.status,
        app.isEnabledForTenant ? "enabled" : app.isInstalled ? "disabled" : "not installed"
      ]
        .join(" ")
        .toLowerCase()
        .includes(normalizedSearch)
    );
  }, [apps, searchTerm]);

  if (apps.length === 0) {
    return <StateMessage title="No catalog apps" variant="empty">No mini-apps are registered yet.</StateMessage>;
  }

  return (
    <section className="tenant-admin-section">
      <div className="tenant-section-toolbar">
        <SearchField
          className="tenant-section-search"
          label="Search mini-apps"
          onChange={setSearchTerm}
          placeholder="Search mini-apps..."
          value={searchTerm}
        />
        <span>{filteredApps.length} of {apps.length} mini-apps</span>
      </div>

      {filteredApps.length === 0 ? (
        <StateMessage title="No mini-apps match" variant="empty">
          Try a different app name, key, category, or status.
        </StateMessage>
      ) : null}

      <div className="tenant-admin-card-grid">
      {filteredApps.map((app) => {
        const catalogApp = catalogByAppId.get(app.appId);
        const canInstall = isPlatformAdmin && !app.isInstalled && app.isCatalogEnabled;
        const isBusy = busyKey === `app:${app.appId}` || busyKey === `install:${app.appId}`;

        return (
          <Surface as="article" className="tenant-enable-card" key={app.appId}>
            <div className="tenant-card-head">
              <AppGlyph app={{ appKey: app.appKey, category: app.category, iconUrl: null, name: app.name }} size={34} />
              <div>
                <span className="section-kicker">{app.category}</span>
                <h2>{app.name}</h2>
              </div>
              <StatusBadge tone={app.isEnabledForTenant ? "success" : app.isInstalled ? "warning" : "neutral"}>
                {app.isEnabledForTenant ? "Enabled" : app.isInstalled ? "Disabled" : "Not installed"}
              </StatusBadge>
            </div>
            <p>{app.description}</p>
            <dl className="metadata-list">
              <div>
                <dt>Version</dt>
                <dd>{app.version}</dd>
              </div>
              <div>
                <dt>Tenant status</dt>
                <dd>{app.status}</dd>
              </div>
            </dl>
            <div className="tenant-card-actions">
              {canInstall && catalogApp ? (
                <Button disabled={isBusy} variant="primary" onClick={() => onInstall(app.appId)}>
                  {isBusy ? "Installing..." : "Install"}
                </Button>
              ) : (
                <Button
                  disabled={!app.isInstalled || isBusy}
                  variant={app.isEnabledForTenant ? "secondary" : "primary"}
                  onClick={() => onToggle(app, !app.isEnabledForTenant)}
                >
                  {isBusy
                    ? "Saving..."
                    : app.isEnabledForTenant
                      ? "Disable for tenant"
                      : "Enable for tenant"}
                </Button>
              )}
            </div>
          </Surface>
        );
      })}
      </div>
    </section>
  );
}

type WorkflowsSectionProps = {
  workflows: WorkflowDefinitionSummary[];
};

function WorkflowsSection({ workflows }: WorkflowsSectionProps) {
  const [searchTerm, setSearchTerm] = useState("");
  const filteredWorkflows = useMemo(() => {
    const normalizedSearch = searchTerm.trim().toLowerCase();
    if (!normalizedSearch) {
      return workflows;
    }

    return workflows.filter((workflow) =>
      [
        workflow.name,
        workflow.workflowKey,
        workflow.description,
        workflow.moduleKey ?? "platform",
        workflow.isEnabled ? "enabled" : "disabled"
      ]
        .join(" ")
        .toLowerCase()
        .includes(normalizedSearch)
    );
  }, [searchTerm, workflows]);

  if (workflows.length === 0) {
    return (
      <StateMessage title="No workflows configured" variant="empty">
        Workflow templates for maker-checker, document routing, and exceptions will appear here.
      </StateMessage>
    );
  }

  return (
    <section className="tenant-admin-section">
      <div className="tenant-section-toolbar">
        <SearchField
          className="tenant-section-search"
          label="Search workflows"
          onChange={setSearchTerm}
          placeholder="Search maker-checker, document routing..."
          value={searchTerm}
        />
        <span>{filteredWorkflows.length} of {workflows.length} workflows</span>
      </div>

      {filteredWorkflows.length === 0 ? (
        <StateMessage title="No workflows match" variant="empty">
          Try a different workflow name, module, key, or status.
        </StateMessage>
      ) : null}

      <div className="tenant-widget-card-grid">
        {filteredWorkflows.map((workflow) => (
          <Surface as="article" className="tenant-widget-card tenant-workflow-card" key={workflow.id}>
            <div className="tenant-widget-card-head">
              <span className="tenant-widget-glyph">
                <Icon name="wave" size={19} />
              </span>
              <div>
                <span className="section-kicker">{workflow.moduleKey ?? "platform"}</span>
                <h2>{workflow.name}</h2>
              </div>
              <StatusBadge tone={workflow.isEnabled ? "success" : "warning"}>
                {workflow.isEnabled ? "Enabled" : "Disabled"}
              </StatusBadge>
            </div>
            <p>{workflow.description}</p>
            <dl className="metadata-list">
              <div>
                <dt>Active instances</dt>
                <dd>{workflow.activeInstances}</dd>
              </div>
              <div>
                <dt>Open tasks</dt>
                <dd>{workflow.openTasks}</dd>
              </div>
            </dl>
          </Surface>
        ))}
      </div>
    </section>
  );
}

type WidgetsSectionProps = {
  busyKey: string | null;
  widgets: TenantWidgetAvailability[];
  onToggle: (widget: TenantWidgetAvailability, isEnabled: boolean) => void;
};

function WidgetsSection({ busyKey, widgets, onToggle }: WidgetsSectionProps) {
  const [searchTerm, setSearchTerm] = useState("");
  const filteredWidgets = useMemo(() => {
    const normalizedSearch = searchTerm.trim().toLowerCase();
    if (!normalizedSearch) {
      return widgets;
    }

    return widgets.filter((widget) =>
      [
        widget.name,
        widget.widgetKey,
        widget.appName,
        widget.appKey,
        widget.description,
        widget.isEnabledForTenant ? "enabled" : "disabled"
      ]
        .join(" ")
        .toLowerCase()
        .includes(normalizedSearch)
    );
  }, [searchTerm, widgets]);

  if (widgets.length === 0) {
    return (
      <StateMessage title="No widgets available" variant="empty">
        Install tenant mini-apps to make their widgets available for enablement.
      </StateMessage>
    );
  }

  return (
    <section className="tenant-admin-section">
      <div className="tenant-section-toolbar">
        <SearchField
          className="tenant-section-search"
          label="Search widgets"
          onChange={setSearchTerm}
          placeholder="Search widgets..."
          value={searchTerm}
        />
        <span>{filteredWidgets.length} of {widgets.length} widgets</span>
      </div>

      {filteredWidgets.length === 0 ? (
        <StateMessage title="No widgets match" variant="empty">
          Try a different widget name, app name, key, or status.
        </StateMessage>
      ) : null}

      <div className="tenant-widget-card-grid">
      {filteredWidgets.map((widget) => {
        const isBusy = busyKey === `widget:${widget.widgetId}`;
        return (
          <Surface as="article" className="tenant-widget-card" key={widget.widgetId}>
            <div className="tenant-widget-card-head">
              <span className="tenant-widget-glyph">
                <Icon name="grid" size={19} />
              </span>
              <div>
                <span className="section-kicker">{widget.appName}</span>
                <h2>{widget.name}</h2>
              </div>
              <StatusBadge tone={widget.isEnabledForTenant ? "success" : "warning"}>
                {widget.isEnabledForTenant ? "Enabled" : "Disabled"}
              </StatusBadge>
            </div>
            <p>{widget.description}</p>
            <dl className="metadata-list">
              <div>
                <dt>Widget key</dt>
                <dd>{widget.widgetKey}</dd>
              </div>
              <div>
                <dt>App key</dt>
                <dd>{widget.appKey}</dd>
              </div>
            </dl>
            <Button
              disabled={isBusy}
              variant={widget.isEnabledForTenant ? "secondary" : "primary"}
              onClick={() => onToggle(widget, !widget.isEnabledForTenant)}
            >
              {isBusy ? "Saving..." : widget.isEnabledForTenant ? "Disable" : "Enable"}
            </Button>
          </Surface>
        );
      })}
      </div>
    </section>
  );
}

type BrandingSectionProps = {
  branding: TenantBrandingSettings;
  isSaving: boolean;
  onSave: (request: TenantBrandingSettingsRequest) => void;
};

function BrandingSection({ branding, isSaving, onSave }: BrandingSectionProps) {
  const [form, setForm] = useState<TenantBrandingSettingsRequest>(() => toBrandingForm(branding));
  const [assetError, setAssetError] = useState("");

  useEffect(() => {
    setForm(toBrandingForm(branding));
  }, [branding]);

  const setField = (field: keyof TenantBrandingSettingsRequest, value: string) => {
    setAssetError("");
    setForm((current) => ({ ...current, [field]: value }));
  };

  const handleSubmit = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    onSave(normalizeBrandingForm(form));
  };

  return (
    <div className="tenant-branding-layout">
      <Surface className="tenant-form-surface">
        <form className="tenant-form-grid" onSubmit={handleSubmit}>
          <TextField label="Display name override" value={form.displayNameOverride ?? ""} onChange={(value) => setField("displayNameOverride", value)} />
          <AssetField
            label="Logo URL"
            value={form.logoUrl ?? ""}
            onChange={(value) => setField("logoUrl", value)}
            onError={setAssetError}
          />
          <AssetField
            label="Background image URL"
            value={form.backgroundImageUrl ?? ""}
            onChange={(value) => setField("backgroundImageUrl", value)}
            onError={setAssetError}
          />
          <ColorField label="Background color" value={form.backgroundColor ?? ""} onChange={(value) => setField("backgroundColor", value)} placeholder="#f4f7fb" />
          <ColorField label="Primary color" value={form.primaryColor ?? ""} onChange={(value) => setField("primaryColor", value)} placeholder="#174ea6" />
          <ColorField label="Accent color" value={form.accentColor ?? ""} onChange={(value) => setField("accentColor", value)} placeholder="#0f766e" />
          <ColorField label="Surface color" value={form.surfaceColor ?? ""} onChange={(value) => setField("surfaceColor", value)} placeholder="#ffffff" />
          {assetError ? (
            <div className="tenant-form-error" role="alert">
              {assetError}
            </div>
          ) : null}
          <div className="tenant-form-actions">
            <Button disabled={isSaving} type="submit" variant="primary">
              {isSaving ? "Saving..." : "Save branding"}
            </Button>
          </div>
        </form>
      </Surface>
      <Surface className="tenant-brand-preview">
        <div
          className="tenant-brand-preview-shell"
          style={{
            backgroundColor: form.backgroundColor || "#f4f7fb",
            backgroundImage: form.backgroundImageUrl ? `url("${form.backgroundImageUrl}")` : "none"
          }}
        >
          <div
            className="tenant-brand-preview-bar"
            style={{
              background: form.surfaceColor || "#ffffff",
              color: form.primaryColor || "#174ea6"
            }}
          >
            <span>{form.logoUrl ? <img src={form.logoUrl} alt="" /> : null}</span>
            <strong>{form.displayNameOverride || branding.businessUnitName}</strong>
          </div>
          <div className="tenant-brand-preview-card" style={{ background: form.surfaceColor || "#ffffff" }}>
            <strong>Workspace portal preview</strong>
            <p style={{ color: form.accentColor || "#0f766e" }}>Tenant accent and action color</p>
          </div>
        </div>
      </Surface>
    </div>
  );
}

type AnnouncementSectionProps = {
  announcement: TenantAnnouncement;
  isSaving: boolean;
  onSave: (request: TenantAnnouncementRequest) => void;
};

function AnnouncementSection({ announcement, isSaving, onSave }: AnnouncementSectionProps) {
  const [form, setForm] = useState<TenantAnnouncementRequest>(() => toAnnouncementForm(announcement));

  useEffect(() => {
    setForm(toAnnouncementForm(announcement));
  }, [announcement]);

  const handleSubmit = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    onSave(form);
  };

  return (
    <div className="tenant-branding-layout">
      <Surface className="tenant-form-surface">
        <form className="tenant-form-grid" onSubmit={handleSubmit}>
          <TextField label="Title" value={form.title} onChange={(value) => setForm((current) => ({ ...current, title: value }))} />
          <label className="field saas-field tenant-form-field tenant-form-field-wide">
            <span>Message</span>
            <textarea
              rows={4}
              value={form.message}
              onChange={(event) => setForm((current) => ({ ...current, message: event.target.value }))}
            />
          </label>
          <label className="field saas-field tenant-form-field">
            <span>Tone</span>
            <select
              value={form.tone}
              onChange={(event) =>
                setForm((current) => ({
                  ...current,
                  tone: event.target.value as TenantAnnouncementRequest["tone"]
                }))
              }
            >
              <option value="info">Info</option>
              <option value="success">Success</option>
              <option value="warning">Warning</option>
              <option value="critical">Critical</option>
            </select>
          </label>
          <TextField label="Starts at" type="datetime-local" value={toDateTimeLocal(form.startsAt)} onChange={(value) => setForm((current) => ({ ...current, startsAt: fromDateTimeLocal(value) }))} />
          <TextField label="Ends at" type="datetime-local" value={toDateTimeLocal(form.endsAt)} onChange={(value) => setForm((current) => ({ ...current, endsAt: fromDateTimeLocal(value) }))} />
          <label className="tenant-check-field">
            <input
              type="checkbox"
              checked={form.isEnabled}
              onChange={(event) => setForm((current) => ({ ...current, isEnabled: event.target.checked }))}
            />
            <span>Enable banner</span>
          </label>
          <label className="tenant-check-field">
            <input
              type="checkbox"
              checked={form.isDismissible}
              onChange={(event) => setForm((current) => ({ ...current, isDismissible: event.target.checked }))}
            />
            <span>Allow users to dismiss</span>
          </label>
          <div className="tenant-form-actions">
            <Button disabled={isSaving} type="submit" variant="primary">
              {isSaving ? "Saving..." : "Save announcement"}
            </Button>
          </div>
        </form>
      </Surface>
      <Surface className="tenant-announcement-preview">
        <div className={`tenant-announcement-banner tenant-announcement-${form.tone}`}>
          <div>
            <strong>{form.title || "Announcement title"}</strong>
            <span>{form.message || "Announcement message preview"}</span>
          </div>
        </div>
      </Surface>
    </div>
  );
}

type TextFieldProps = {
  label: string;
  onChange: (value: string) => void;
  placeholder?: string;
  type?: string;
  value: string;
};

const maximumBrandAssetBytes = 512 * 1024;
const brandAssetMimeTypes = new Set([
  "image/gif",
  "image/jpeg",
  "image/png",
  "image/svg+xml",
  "image/webp"
]);

function TextField({ label, onChange, placeholder, type = "text", value }: TextFieldProps) {
  return (
    <label className="field saas-field tenant-form-field">
      <span>{label}</span>
      <input
        placeholder={placeholder}
        type={type}
        value={value}
        onChange={(event) => onChange(event.target.value)}
      />
    </label>
  );
}

type ColorFieldProps = {
  label: string;
  onChange: (value: string) => void;
  placeholder: string;
  value: string;
};

function ColorField({ label, onChange, placeholder, value }: ColorFieldProps) {
  const inputId = useId();
  const colorInputRef = useRef<HTMLInputElement>(null);
  const pickerValue = toColorPickerValue(value || placeholder);

  return (
    <div className="field saas-field tenant-form-field tenant-color-field">
      <label htmlFor={inputId}>{label}</label>
      <span className="tenant-color-control">
        <button
          className="tenant-color-swatch"
          style={{ backgroundColor: pickerValue }}
          type="button"
          aria-label={`Choose ${label.toLowerCase()}`}
          onClick={() => colorInputRef.current?.click()}
        />
        <input
          id={inputId}
          placeholder={placeholder}
          value={value}
          onFocus={() => colorInputRef.current?.click()}
          onChange={(event) => onChange(event.target.value)}
        />
        <input
          ref={colorInputRef}
          aria-label={`${label} color picker`}
          className="tenant-color-native"
          type="color"
          value={pickerValue}
          onChange={(event) => onChange(event.target.value)}
        />
      </span>
    </div>
  );
}

type AssetFieldProps = {
  label: string;
  onChange: (value: string) => void;
  onError: (message: string) => void;
  value: string;
};

function AssetField({ label, onChange, onError, value }: AssetFieldProps) {
  const inputId = useId();
  const fileInputRef = useRef<HTMLInputElement>(null);

  const handleFileChange = (event: ChangeEvent<HTMLInputElement>) => {
    const file = event.target.files?.[0];
    event.target.value = "";

    if (!file) {
      return;
    }

    if (!brandAssetMimeTypes.has(file.type)) {
      onError("Upload a PNG, JPG, WebP, GIF, or SVG image.");
      return;
    }

    if (file.size > maximumBrandAssetBytes) {
      onError("Upload an image smaller than 512 KB for local tenant branding.");
      return;
    }

    const reader = new FileReader();
    reader.onload = () => {
      if (typeof reader.result === "string") {
        onError("");
        onChange(reader.result);
      }
    };
    reader.onerror = () => onError("Unable to read the selected image.");
    reader.readAsDataURL(file);
  };

  return (
    <div className="field saas-field tenant-form-field tenant-asset-field">
      <label htmlFor={inputId}>{label}</label>
      <span className="tenant-asset-control">
        <input
          id={inputId}
          value={value}
          onChange={(event) => onChange(event.target.value)}
          placeholder={label.includes("Background") ? "https://... or upload image" : "https://... or upload logo"}
        />
        <Button
          size="sm"
          variant="secondary"
          onClick={() => fileInputRef.current?.click()}
        >
          Upload
        </Button>
        {value ? (
          <button className="tenant-asset-clear" type="button" onClick={() => onChange("")}>
            Clear
          </button>
        ) : null}
        <input
          ref={fileInputRef}
          className="sr-only"
          type="file"
          accept="image/png,image/jpeg,image/webp,image/gif,image/svg+xml"
          onChange={handleFileChange}
        />
      </span>
    </div>
  );
}

function toColorPickerValue(value: string) {
  if (/^#[0-9a-fA-F]{6}$/.test(value)) {
    return value;
  }

  if (/^#[0-9a-fA-F]{3}$/.test(value)) {
    const [, red, green, blue] = value;
    return `#${red}${red}${green}${green}${blue}${blue}`;
  }

  return "#174ea6";
}

function toBrandingForm(branding: TenantBrandingSettings): TenantBrandingSettingsRequest {
  return {
    displayNameOverride: branding.displayNameOverride ?? "",
    logoUrl: branding.logoUrl ?? "",
    backgroundImageUrl: branding.backgroundImageUrl ?? "",
    backgroundColor: branding.backgroundColor ?? "",
    primaryColor: branding.primaryColor ?? "",
    accentColor: branding.accentColor ?? "",
    surfaceColor: branding.surfaceColor ?? ""
  };
}

function normalizeBrandingForm(form: TenantBrandingSettingsRequest): TenantBrandingSettingsRequest {
  return Object.fromEntries(
    Object.entries(form).map(([key, value]) => [key, typeof value === "string" && value.trim() === "" ? null : value])
  ) as TenantBrandingSettingsRequest;
}

function toAnnouncementForm(announcement: TenantAnnouncement): TenantAnnouncementRequest {
  return {
    title: announcement.title,
    message: announcement.message,
    tone: announcement.tone,
    isEnabled: announcement.isEnabled,
    startsAt: announcement.startsAt,
    endsAt: announcement.endsAt,
    isDismissible: announcement.isDismissible
  };
}

function toDateTimeLocal(value?: string | null) {
  return value ? value.slice(0, 16) : "";
}

function fromDateTimeLocal(value: string) {
  return value ? new Date(value).toISOString() : null;
}

function toErrorMessage(error: unknown, fallbackMessage: string) {
  return error instanceof Error ? error.message : fallbackMessage;
}
