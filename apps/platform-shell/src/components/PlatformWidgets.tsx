import { useEffect, useState } from "react";
import { getPlatformInsightsData, listWorkspaces, type PlatformInsightsData, type Workspace } from "../lib/platformApi";

type PlatformWidgetProps = {
  workspaceId?: string;
  compact?: boolean;
  onNavigate?: (route: string) => void;
};

export function PlatformInsightsWidget({ workspaceId, compact = false }: PlatformWidgetProps) {
  const [data, setData] = useState<PlatformInsightsData>();
  const [errorMessage, setErrorMessage] = useState("");

  useEffect(() => {
    const controller = new AbortController();

    getPlatformInsightsData(workspaceId, controller.signal)
      .then((insights) => {
        setData(insights);
        setErrorMessage("");
      })
      .catch((error: unknown) => {
        if (!controller.signal.aborted) {
          setErrorMessage(error instanceof Error ? error.message : "Unable to load platform insights.");
        }
      });

    return () => controller.abort();
  }, [workspaceId]);

  if (errorMessage) {
    return (
      <div className="platform-widget-state" role="alert">
        <strong>Insights unavailable</strong>
        <span>{errorMessage}</span>
      </div>
    );
  }

  if (!data) {
    return (
      <div className="platform-widget-state" aria-busy="true">
        <strong>Loading insights</strong>
        <span>Checking your apps and workspace activity.</span>
      </div>
    );
  }

  const metrics = [
    { label: "My Apps", value: data.myAppsCount },
    { label: "Workspaces", value: data.workspaceCount },
    { label: "Shared With Me", value: data.sharedWorkspaceCount },
    {
      label: workspaceId ? "Widgets Here" : "Available Widgets",
      value: workspaceId ? data.currentWorkspaceWidgetCount : data.availableWidgetCount
    }
  ];

  return (
    <div className={compact ? "platform-insights-grid compact" : "platform-insights-grid"}>
      {metrics.map((metric) => (
        <div key={metric.label} className="platform-insight-metric">
          <strong>{metric.value}</strong>
          <span>{metric.label}</span>
        </div>
      ))}
    </div>
  );
}

export function PlatformNotificationsWidget() {
  return (
    <div className="notification-list platform-widget-list">
      <p>
        <strong>Procurement:</strong> Approval and request notifications will appear here.
      </p>
      <p>
        <strong>Workspace:</strong> Sharing updates and workspace changes stay visible here.
      </p>
      <p>
        <strong>Platform:</strong> App and admin activity summaries stay visible.
      </p>
    </div>
  );
}

export function PlatformRecentActivityWidget() {
  return (
    <div className="activity-list platform-widget-list">
      <p>
        <span className="activity-dot activity-dot-blue" /> Workspace builder is ready for saved layouts.
      </p>
      <p>
        <span className="activity-dot activity-dot-green" /> Procurement widgets can render real data.
      </p>
      <p>
        <span className="activity-dot" /> Shared workspace access is managed by the owner.
      </p>
    </div>
  );
}

export function PlatformWorkspaceShortcutsWidget({ workspaceId, onNavigate }: PlatformWidgetProps) {
  const [workspaces, setWorkspaces] = useState<Workspace[]>([]);
  const [errorMessage, setErrorMessage] = useState("");

  useEffect(() => {
    const controller = new AbortController();

    listWorkspaces(controller.signal)
      .then((items) => {
        setWorkspaces(items);
        setErrorMessage("");
      })
      .catch((error: unknown) => {
        if (!controller.signal.aborted) {
          setErrorMessage(error instanceof Error ? error.message : "Unable to load workspace shortcuts.");
        }
      });

    return () => controller.abort();
  }, []);

  if (errorMessage) {
    return (
      <div className="platform-widget-state" role="alert">
        <strong>Shortcuts unavailable</strong>
        <span>{errorMessage}</span>
      </div>
    );
  }

  const shortcuts = workspaces.filter((workspace) => workspace.id !== workspaceId).slice(0, 4);

  return (
    <div className="shortcut-list platform-widget-list">
      {shortcuts.length > 0 ? (
        shortcuts.map((workspace) => (
          <button key={workspace.id} type="button" onClick={() => onNavigate?.(`/workspaces?workspaceId=${workspace.id}`)}>
            {workspace.name}
          </button>
        ))
      ) : (
        <button type="button" onClick={() => onNavigate?.("/workspaces")}>
          Open workspace builder
        </button>
      )}
      <button className="shortcut-create" type="button" onClick={() => onNavigate?.("/workspaces")}>
        + Create workspace
      </button>
    </div>
  );
}

