import { useCallback, useEffect, useMemo, useState, type ComponentType } from "react";
import { documentTrackingApiBaseUrl } from "../lib/documentTrackingModule";
import { issueAppToken, type CurrentUserContext, type WorkspaceWidget } from "../lib/platformApi";
import { procurementApiBaseUrl } from "../lib/procurementModule";
import { InMemoryAppTokenProvider, type AppTokenMetadata } from "../runtime/appTokenProvider";
import {
  createPlatformEventBus,
  type RecordOpenRequest,
  type WidgetRuntimeContext
} from "../runtime/platformRuntime";
import {
  PlatformInsightsWidget,
  PlatformNotificationsWidget,
  PlatformRecentActivityWidget,
  PlatformWorkspaceShortcutsWidget
} from "./PlatformWidgets";
import { RemoteModuleBoundary } from "./RemoteModuleBoundary";

type WidgetRemoteRendererProps = {
  workspaceId: string;
  businessUnitId: string;
  widget: WorkspaceWidget;
  currentUser?: CurrentUserContext;
  onNavigate?: (route: string) => void;
};

type RemoteWidgetProps = {
  widgetContext: WidgetRuntimeContext;
};

type WidgetRemoteModule =
  | ComponentType<RemoteWidgetProps>
  | {
      [exportName: string]: unknown;
      default?:
        | ComponentType<RemoteWidgetProps>
        | Record<string, unknown>;
    };

type RuntimeState = "loading" | "ready" | "error";

export function WidgetRemoteRenderer({
  workspaceId,
  businessUnitId,
  widget,
  currentUser,
  onNavigate
}: WidgetRemoteRendererProps) {
  if (widget.appKey === "platform") {
    return (
      <div className="workspace-widget-runtime" data-runtime-state="ready">
        <PlatformWidgetRenderer
          widgetKey={widget.widgetKey}
          workspaceId={workspaceId}
          onNavigate={onNavigate}
        />
      </div>
    );
  }

  const [RemoteWidget, setRemoteWidget] = useState<ComponentType<{ widgetContext: WidgetRuntimeContext }>>();
  const [loadError, setLoadError] = useState<Error>();
  const [appTokenMetadata, setAppTokenMetadata] = useState<AppTokenMetadata>();
  const [runtimeState, setRuntimeState] = useState<RuntimeState>("loading");

  const eventBus = useMemo(
    () =>
      createPlatformEventBus({
        onEvent(event) {
          if (event.type === "REMOTE_MODULE_READY") {
            setRuntimeState("ready");
          }

          if (event.type === "REMOTE_MODULE_ERROR") {
            setRuntimeState("error");
            setLoadError(new Error(event.payload.message));
          }
        },
        onInvalidEvent(event, error) {
          console.warn("Rejected invalid widget runtime event", error, event);
        }
      }),
    []
  );

  const handleTokenError = useCallback((error: unknown) => {
    setLoadError(error instanceof Error ? error : new Error("Unable to request a widget app token."));
    setRuntimeState("error");
  }, []);

  const appTokenProvider = useMemo(
    () =>
      new InMemoryAppTokenProvider({
        appId: widget.appId,
        requestToken: issueAppToken,
        onTokenUpdated: setAppTokenMetadata,
        onRefreshError: handleTokenError
      }),
    [handleTokenError, widget.appId]
  );

  useEffect(() => {
    const allowedOrigin = validateRemoteEntryOrigin(widget.remoteEntryUrl, widget.allowedOrigins);
    if (!allowedOrigin.ok) {
      setLoadError(new Error(allowedOrigin.message));
      setRuntimeState("error");
      return;
    }

    let isActive = true;
    loadRemoteWidget(widget)
      .then((component) => {
        if (isActive) {
          setRemoteWidget(() => component);
        }
      })
      .catch((error: unknown) => {
        if (isActive) {
          setLoadError(error instanceof Error ? error : new Error("Unable to load widget remote module."));
          setRuntimeState("error");
        }
      });

    return () => {
      isActive = false;
    };
  }, [widget]);

  useEffect(() => {
    const controller = new AbortController();

    appTokenProvider.start(controller.signal).catch((error: unknown) => {
      if (!controller.signal.aborted) {
        handleTokenError(error);
      }
    });

    return () => {
      controller.abort();
      appTokenProvider.stop();
    };
  }, [appTokenProvider, handleTokenError]);

  const notifySuccess = useCallback(
    (message: string, options?: { title?: string }) => {
      eventBus.emit({
        type: "SHELL_NOTIFY_SUCCESS",
        payload: {
          appKey: widget.appKey,
          message,
          title: options?.title
        }
      });
    },
    [eventBus, widget.appKey]
  );

  const notifyError = useCallback(
    (message: string, options?: { title?: string }) => {
      eventBus.emit({
        type: "SHELL_NOTIFY_ERROR",
        payload: {
          appKey: widget.appKey,
          message,
          title: options?.title
        }
      });
    },
    [eventBus, widget.appKey]
  );

  const openRecord = useCallback(
    (request: RecordOpenRequest) => {
      eventBus.emit({
        type: "RECORD_OPEN_REQUESTED",
        payload: request
      });
      if (request.route) {
        onNavigate?.(request.route);
      }
    },
    [eventBus, onNavigate]
  );

  const widgetContext = useMemo<WidgetRuntimeContext | undefined>(() => {
    if (!currentUser || !appTokenMetadata) {
      return undefined;
    }

    const tokenTeamIds = new Set(appTokenMetadata.teamIds);
    const businessUnit = currentUser.businessUnits.find((unit) => unit.id === businessUnitId) ?? null;

    return {
      workspaceId,
      workspaceWidgetId: widget.id,
      config: widget.config ?? {},
      currentUser: {
        userId: currentUser.userId,
        email: currentUser.email,
        displayName: currentUser.displayName,
        roles: currentUser.roles,
        teams: currentUser.teams
          .filter((team) => tokenTeamIds.has(team.id))
          .map((team) => ({
            id: team.id,
            name: team.name,
            businessUnitId: team.businessUnitId
          }))
      },
      businessUnit,
      app: {
        id: widget.appId,
        appKey: widget.appKey,
        name: widget.appName,
        version: widget.appVersion,
        remoteEntryUrl: widget.remoteEntryUrl,
        moduleScope: widget.moduleScope,
        exposedModule: "./App",
        apiBaseUrl: getApiBaseUrl(widget.appKey),
        runningInsidePlatform: true
      },
      widget: {
        id: widget.id,
        widgetId: widget.widgetId,
        widgetKey: widget.widgetKey,
        name: widget.name,
        description: widget.description,
        remoteEntryUrl: widget.remoteEntryUrl,
        moduleScope: widget.moduleScope,
        exposedModule: widget.exposedModule,
        requiredPermission: widget.requiredPermission,
        configSchema: widget.configSchema
      },
      permissions: appTokenMetadata.permissions,
      getAppToken: () => appTokenProvider.getAppToken(),
      notifications: {
        success: notifySuccess,
        error: notifyError
      },
      navigation: {
        navigateTo(route) {
          onNavigate?.(route);
        },
        openRecord
      },
      eventBus
    };
  }, [
    appTokenMetadata,
    appTokenProvider,
    businessUnitId,
    currentUser,
    eventBus,
    notifyError,
    notifySuccess,
    onNavigate,
    openRecord,
    widget,
    workspaceId
  ]);

  if (loadError) {
    return (
      <div className="workspace-widget-state workspace-widget-state-error" role="alert">
        <strong>{widget.name} unavailable</strong>
        <span>{loadError.message}</span>
      </div>
    );
  }

  if (!RemoteWidget || !widgetContext) {
    return (
      <div className="workspace-widget-state" aria-busy="true">
        <strong>Loading {widget.name}</strong>
        <span>Preparing widget runtime.</span>
      </div>
    );
  }

  return (
    <RemoteModuleBoundary moduleName={widget.name}>
      <div className="workspace-widget-runtime" data-runtime-state={runtimeState}>
        <RemoteWidget widgetContext={widgetContext} />
      </div>
    </RemoteModuleBoundary>
  );
}

type PlatformWidgetRendererProps = {
  widgetKey: string;
  workspaceId: string;
  onNavigate?: (route: string) => void;
};

function PlatformWidgetRenderer({ widgetKey, workspaceId, onNavigate }: PlatformWidgetRendererProps) {
  if (widgetKey === "platform-insights") {
    return <PlatformInsightsWidget workspaceId={workspaceId} compact />;
  }

  if (widgetKey === "platform-notifications") {
    return <PlatformNotificationsWidget />;
  }

  if (widgetKey === "platform-recent-activity") {
    return <PlatformRecentActivityWidget />;
  }

  if (widgetKey === "platform-workspace-shortcuts") {
    return <PlatformWorkspaceShortcutsWidget workspaceId={workspaceId} compact onNavigate={onNavigate} />;
  }

  return (
    <div className="workspace-widget-state workspace-widget-state-error" role="alert">
      <strong>Platform widget unavailable</strong>
      <span>Unsupported platform widget '{widgetKey}'.</span>
    </div>
  );
}

async function loadRemoteWidget(
  widget: WorkspaceWidget
): Promise<ComponentType<{ widgetContext: WidgetRuntimeContext }>> {
  if (widget.moduleScope === "procurement") {
    if (widget.exposedModule === "./widgets/PendingApprovals") {
      return extractWidgetComponent(
        (await import("procurementWeb/widgets/PendingApprovals")) as WidgetRemoteModule,
        "PendingApprovalsWidget"
      );
    }

    if (widget.exposedModule === "./widgets/MyPurchaseRequests") {
      return extractWidgetComponent(
        (await import("procurementWeb/widgets/MyPurchaseRequests")) as WidgetRemoteModule,
        "MyPurchaseRequestsWidget"
      );
    }

    if (widget.exposedModule === "./widgets/RequestStatus") {
      return extractWidgetComponent(
        (await import("procurementWeb/widgets/RequestStatus")) as WidgetRemoteModule,
        "RequestStatusWidget"
      );
    }

    if (widget.exposedModule === "./widgets/SpendTrend") {
      return extractWidgetComponent(
        (await import("procurementWeb/widgets/SpendTrend")) as WidgetRemoteModule,
        "SpendTrendWidget"
      );
    }
  }

  if (widget.moduleScope === "documentTracking") {
    if (widget.exposedModule === "./widgets/DocumentStatusSummary") {
      return extractWidgetComponent(
        (await import("documentTrackingWeb/widgets/DocumentStatusSummary")) as WidgetRemoteModule,
        "DocumentStatusSummaryWidget"
      );
    }

    if (widget.exposedModule === "./widgets/DocumentAging") {
      return extractWidgetComponent(
        (await import("documentTrackingWeb/widgets/DocumentAging")) as WidgetRemoteModule,
        "DocumentAgingWidget"
      );
    }
  }

  throw new Error(`Unsupported widget exposed module '${widget.exposedModule}'.`);
}

function extractWidgetComponent(
  moduleExports: WidgetRemoteModule,
  exportName: string
) {
  if (typeof moduleExports === "function") {
    return moduleExports as ComponentType<{ widgetContext: WidgetRuntimeContext }>;
  }

  const namedExport = moduleExports[exportName] as ComponentType<RemoteWidgetProps> | undefined;
  const defaultExport = moduleExports.default;
  const defaultNamedExport =
    typeof defaultExport === "function"
      ? undefined
      : defaultExport?.[exportName] as ComponentType<RemoteWidgetProps> | undefined;
  const component =
    namedExport ?? (typeof defaultExport === "function" ? defaultExport : defaultNamedExport);

  if (!component) {
    throw new Error(`Widget remote did not expose ${exportName}.`);
  }

  return component as ComponentType<{ widgetContext: WidgetRuntimeContext }>;
}

function validateRemoteEntryOrigin(
  remoteEntryUrl: string,
  allowedOrigins: string[]
): { ok: true } | { ok: false; message: string } {
  let remoteOrigin: string;
  try {
    remoteOrigin = new URL(remoteEntryUrl).origin;
  } catch {
    return { ok: false, message: "Widget remoteEntryUrl is not a valid absolute URL." };
  }

  const normalizedAllowedOrigins = allowedOrigins.map((origin) => {
    try {
      return new URL(origin).origin;
    } catch {
      return origin;
    }
  });

  return normalizedAllowedOrigins.includes(remoteOrigin)
    ? { ok: true }
    : {
        ok: false,
        message: `Widget remote origin '${remoteOrigin}' is not allowlisted.`
      };
}

function getApiBaseUrl(appKey: string) {
  if (appKey === "procurement") {
    return procurementApiBaseUrl;
  }

  if (appKey === "document-tracking") {
    return documentTrackingApiBaseUrl;
  }

  return "";
}
