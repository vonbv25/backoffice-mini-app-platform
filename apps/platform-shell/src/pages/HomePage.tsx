import { useEffect, useState, type CSSProperties } from "react";
import { useNavigate, useOutletContext } from "react-router-dom";
import { AppShortcutRow } from "../components/AppShortcutRow";
import { Icon } from "../components/Icon";
import type { ShellOutletContext } from "../components/ShellLayout";
import { WidgetRemoteRenderer } from "../components/WidgetRemoteRenderer";
import {
  getOperationsOverview,
  getHomeWorkspace,
  listWorkspaces,
  setHomeWorkspace,
  type OperationsOverview,
  type Workspace,
  type WorkspaceWidget
} from "../lib/platformApi";

export function HomePage() {
  const navigate = useNavigate();
  const {
    currentUser,
    dismissTenantAnnouncement,
    isAnnouncementDismissed,
    tenantSettings
  } = useOutletContext<ShellOutletContext>();
  const [homeWorkspace, setHomeWorkspaceState] = useState<Workspace | null>(null);
  const [workspaces, setWorkspaces] = useState<Workspace[]>([]);
  const [operationsOverview, setOperationsOverview] = useState<OperationsOverview | null>(null);
  const [isWorkspaceMenuOpen, setIsWorkspaceMenuOpen] = useState(false);
  const [errorMessage, setErrorMessage] = useState("");
  const displayName = currentUser?.displayName ?? "Local Admin";

  useEffect(() => {
    const controller = new AbortController();

    Promise.all([getHomeWorkspace(controller.signal), listWorkspaces(controller.signal)])
      .then(([loadedHomeWorkspace, loadedWorkspaces]) => {
        setHomeWorkspaceState(loadedHomeWorkspace ?? loadedWorkspaces.find((workspace) => workspace.isHome) ?? null);
        setWorkspaces(loadedWorkspaces);
        setErrorMessage("");
      })
      .catch((error: unknown) => {
        if (!controller.signal.aborted) {
          setErrorMessage(error instanceof Error ? error.message : "Unable to load home workspace.");
        }
      });

    return () => controller.abort();
  }, []);

  useEffect(() => {
    const controller = new AbortController();

    getOperationsOverview(controller.signal)
      .then(setOperationsOverview)
      .catch(() => {
        if (!controller.signal.aborted) {
          setOperationsOverview(null);
        }
      });

    return () => controller.abort();
  }, []);

  const handleSetFirstWorkspaceAsHome = async () => {
    const firstWorkspace = workspaces[0];
    if (!firstWorkspace) {
      navigate("/workspaces");
      return;
    }

    try {
      const selected = await setHomeWorkspace(firstWorkspace.id);
      setHomeWorkspaceState(selected);
      setWorkspaces((items) =>
        items.map((workspace) => (workspace.id === selected.id ? selected : { ...workspace, isHome: false }))
      );
    } catch (error) {
      setErrorMessage(error instanceof Error ? error.message : "Unable to set home workspace.");
    }
  };

  const handleSelectHomeWorkspace = async (workspace: Workspace) => {
    const previousWorkspace = homeWorkspace;

    setIsWorkspaceMenuOpen(false);
    setHomeWorkspaceState(workspace);

    if (workspace.id === homeWorkspace?.id) {
      return;
    }

    try {
      const selected = await setHomeWorkspace(workspace.id);
      setHomeWorkspaceState(selected);
      setWorkspaces((items) =>
        items.map((item) => (item.id === selected.id ? selected : { ...item, isHome: false }))
      );
      setErrorMessage("");
    } catch (error) {
      setHomeWorkspaceState(previousWorkspace);
      setErrorMessage(error instanceof Error ? error.message : "Unable to set home workspace.");
    }
  };

  return (
    <section className="reference-home-page">
      {tenantSettings?.announcement && !isAnnouncementDismissed ? (
        <HomeAnnouncement
          announcement={tenantSettings.announcement}
          onDismiss={dismissTenantAnnouncement}
        />
      ) : null}

      <OperationsCommandCenter overview={operationsOverview} displayName={displayName} />

      <AppShortcutRow />

      {errorMessage ? <div className="notice notice-error reference-page-notice">{errorMessage}</div> : null}

      <main className="reference-workspace" aria-label={`${homeWorkspace?.name ?? "My Workspace"} dashboard`}>
        <div className="reference-workspace-head">
          <div>
            <div className="reference-workspace-title reference-workspace-title-menu">
              <button
                className="reference-workspace-select-button"
                type="button"
                aria-expanded={isWorkspaceMenuOpen}
                onClick={() => setIsWorkspaceMenuOpen((isOpen) => !isOpen)}
              >
                <span>{homeWorkspace?.name ?? "My Workspace"}</span>
                <Icon name="chevron" size={14} />
              </button>
              <button
                className="reference-icon-button"
                type="button"
                aria-label="Refresh workspace"
                onClick={() => setHomeWorkspaceState((workspace) => workspace ? { ...workspace } : workspace)}
              >
                <Icon name="refresh" size={15} />
              </button>
              {isWorkspaceMenuOpen ? (
                <div className="reference-workspace-menu">
                  {workspaces.length > 0 ? (
                    workspaces.map((workspace) => (
                      <button
                        className={workspace.id === homeWorkspace?.id ? "active" : ""}
                        key={workspace.id}
                        type="button"
                        onClick={() => void handleSelectHomeWorkspace(workspace)}
                      >
                        <strong>{workspace.name}</strong>
                        <span>
                          {workspace.isOwner ? "Owned" : "Shared"} - {workspace.widgets.length} widgets
                        </span>
                      </button>
                    ))
                  ) : (
                    <div className="reference-workspace-menu-empty">No workspaces available.</div>
                  )}
                </div>
              ) : null}
            </div>
            <p>Good morning, {displayName}. Your most important work is ready.</p>
          </div>
          <div className="reference-workspace-actions">
            <button className="reference-icon-button" type="button" aria-label="Workspace options">
              <Icon name="more" size={19} />
            </button>
          </div>
        </div>

        {!homeWorkspace && workspaces.length > 0 ? (
          <div className="reference-home-callout">
            <span>No home workspace selected.</span>
            <button type="button" onClick={handleSetFirstWorkspaceAsHome}>
              Use first workspace
            </button>
          </div>
        ) : null}

        {homeWorkspace ? (
          <HomeWorkspaceCanvas
            workspace={homeWorkspace}
            currentUser={currentUser}
            onNavigate={navigate}
          />
        ) : null}
      </main>
    </section>
  );
}

type OperationsCommandCenterProps = {
  displayName: string;
  overview: OperationsOverview | null;
};

function OperationsCommandCenter({ displayName, overview }: OperationsCommandCenterProps) {
  const metrics = overview?.metrics ?? [
    { key: "pending-approvals", label: "Pending approvals", value: 0, tone: "warning" },
    { key: "document-sla-risk", label: "Document SLA risk", value: 0, tone: "critical" },
    { key: "active-workflows", label: "Active workflows", value: 0, tone: "info" },
    { key: "audit-evidence", label: "Audit evidence", value: 0, tone: "success" }
  ];

  return (
    <section className="operations-command-center" aria-label="Operations command center">
      <div className="operations-command-copy">
        <span className="operations-kicker">Regulated operations command center</span>
        <h1>Good morning, {displayName}. Your control queues are ready.</h1>
        <p>
          Track maker-checker tasks, document SLA risk, module health, and audit evidence across{" "}
          {overview?.businessUnitName ?? "your tenant"}.
        </p>
      </div>

      <div className="operations-metric-grid">
        {metrics.map((metric) => (
          <article className={`operations-metric-card operations-tone-${metric.tone}`} key={metric.key}>
            <span>{metric.label}</span>
            <strong>{metric.value}</strong>
          </article>
        ))}
      </div>

      <div className="operations-command-panels">
        <article className="operations-panel">
          <div className="operations-panel-head">
            <Icon name="task" size={17} />
            <strong>Workflow task inbox</strong>
          </div>
          {overview && overview.tasks.length > 0 ? (
            <div className="operations-task-list">
              {overview.tasks.map((task) => (
                <div className="operations-task-row" key={task.id}>
                  <div>
                    <strong>{task.title}</strong>
                    <span>{task.workflowName} - {task.subjectId}</span>
                  </div>
                  <em>{task.dueAt ? formatDueDate(task.dueAt) : task.status}</em>
                </div>
              ))}
            </div>
          ) : (
            <p>No open workflow tasks assigned to you.</p>
          )}
        </article>

        <article className="operations-panel">
          <div className="operations-panel-head">
            <Icon name="chart" size={17} />
            <strong>Module health</strong>
          </div>
          {overview && overview.moduleHealth.length > 0 ? (
            <div className="operations-module-list">
              {overview.moduleHealth.map((module) => (
                <div className="operations-module-row" key={module.moduleKey}>
                  <span>
                    <strong>{module.name}</strong>
                    <em>{module.category}</em>
                  </span>
                  <span className="operations-module-status">
                    {module.status}
                    {module.openWorkItems > 0 ? ` - ${module.openWorkItems} open` : ""}
                  </span>
                </div>
              ))}
            </div>
          ) : (
            <p>Installed modules will report operational health here.</p>
          )}
        </article>
      </div>
    </section>
  );
}

type HomeAnnouncementProps = {
  announcement: NonNullable<ShellOutletContext["tenantSettings"]>["announcement"];
  onDismiss: () => void;
};

function HomeAnnouncement({
  announcement,
  onDismiss
}: HomeAnnouncementProps) {
  if (!announcement) {
    return null;
  }

  return (
    <section className={`tenant-announcement-banner home-tenant-announcement tenant-announcement-${announcement.tone}`}>
      <div>
        <strong>{announcement.title}</strong>
        <span>{announcement.message}</span>
      </div>
      {announcement.isDismissible ? (
        <button type="button" onClick={onDismiss} aria-label="Dismiss announcement">
          <Icon name="x" size={16} />
        </button>
      ) : null}
    </section>
  );
}

type HomeWorkspaceCanvasProps = {
  workspace: Workspace;
  currentUser: ShellOutletContext["currentUser"];
  onNavigate: ReturnType<typeof useNavigate>;
};

function HomeWorkspaceCanvas({
  workspace,
  currentUser,
  onNavigate
}: HomeWorkspaceCanvasProps) {
  if (workspace.widgets.length === 0) {
    return (
      <div className="reference-home-workspace-empty">
        <h2>No widgets in this workspace yet</h2>
        <p>Widgets configured in the workspace builder will appear here.</p>
      </div>
    );
  }

  return (
    <div className="reference-dashboard-grid reference-home-workspace-grid">
      {workspace.widgets.map((widget) => (
        <article className="reference-home-workspace-widget" key={widget.id} style={getHomeWidgetStyle(widget)}>
          <div className="workspace-widget-card-header">
            <div className="workspace-widget-title">
              <span className="workspace-widget-icon">
                <Icon name={getHomeWidgetIcon(widget)} size={17} />
              </span>
              <span>
                <strong>{widget.name}</strong>
                <em>{widget.appName}</em>
              </span>
            </div>
          </div>
          <WidgetRemoteRenderer
            workspaceId={workspace.id}
            businessUnitId={workspace.businessUnitId}
            widget={widget}
            currentUser={currentUser}
            onNavigate={onNavigate}
          />
        </article>
      ))}
    </div>
  );
}

function getHomeWidgetStyle(widget: WorkspaceWidget): CSSProperties {
  return {
    gridColumn: `${Math.max(1, widget.x + 1)} / span ${Math.min(12, Math.max(1, widget.width))}`,
    gridRow: `${Math.max(1, widget.y + 1)} / span ${Math.max(1, widget.height)}`
  };
}

function getHomeWidgetIcon(widget: WorkspaceWidget) {
  const label = `${widget.name} ${widget.widgetKey}`.toLowerCase();

  if (label.includes("notification")) {
    return "bell";
  }

  if (label.includes("activity")) {
    return "wave";
  }

  if (label.includes("insight")) {
    return "bulb";
  }

  if (label.includes("task")) {
    return "task";
  }

  if (label.includes("approval")) {
    return "checkBox";
  }

  if (label.includes("procurement") || label.includes("purchase")) {
    return "cart";
  }

  return "box";
}

function formatDueDate(value: string) {
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) {
    return "Due soon";
  }

  return new Intl.DateTimeFormat(undefined, {
    month: "short",
    day: "numeric"
  }).format(date);
}
