import { useCallback, useEffect, useMemo, useState, type ComponentType } from "react";
import { useNavigate } from "react-router-dom";
import type { DocumentTrackingAppProps } from "documentTrackingWeb/DocumentTrackingApp";
import { RemoteModuleBoundary } from "../components/RemoteModuleBoundary";
import { documentTrackingApiBaseUrl, documentTrackingRemoteEntryUrl } from "../lib/documentTrackingModule";
import { getCurrentUser, issueAppToken, type CurrentUserContext } from "../lib/platformApi";
import { InMemoryAppTokenProvider, type AppTokenMetadata } from "../runtime/appTokenProvider";
import {
  createPlatformEventBus,
  type PlatformRuntimeContext,
  type RecordOpenRequest
} from "../runtime/platformRuntime";

type DocumentTrackingRemoteModule = {
  DocumentTrackingApp?: ComponentType<DocumentTrackingAppProps>;
  default?: ComponentType<DocumentTrackingAppProps> | { DocumentTrackingApp?: ComponentType<DocumentTrackingAppProps> };
};

type RemoteRuntimeState = "loading" | "ready" | "error";

const documentTrackingAppId = "07000000-0000-0000-0000-000000000002";

async function loadRemoteDocumentTrackingApp() {
  const moduleExports = (await import("documentTrackingWeb/DocumentTrackingApp")) as
    | DocumentTrackingRemoteModule
    | ComponentType<DocumentTrackingAppProps>;
  const directExport = typeof moduleExports === "function" ? moduleExports : undefined;
  const namedExport = typeof moduleExports === "function" ? undefined : moduleExports.DocumentTrackingApp;
  const defaultExport = typeof moduleExports === "function" ? undefined : moduleExports.default;
  const component =
    directExport ??
    namedExport ??
    (typeof defaultExport === "function" ? defaultExport : defaultExport?.DocumentTrackingApp);

  if (!component) {
    throw new Error("The document tracking remote did not expose a DocumentTrackingApp component.");
  }

  return component;
}

export function DocumentTrackingRemotePage() {
  const navigate = useNavigate();
  const [RemoteDocumentTrackingApp, setRemoteDocumentTrackingApp] =
    useState<ComponentType<DocumentTrackingAppProps>>();
  const [loadError, setLoadError] = useState<Error>();
  const [currentUser, setCurrentUser] = useState<CurrentUserContext>();
  const [appTokenMetadata, setAppTokenMetadata] = useState<AppTokenMetadata>();
  const [runtimeState, setRuntimeState] = useState<RemoteRuntimeState>("loading");

  const eventBus = useMemo(
    () =>
      createPlatformEventBus({
        onEvent(event) {
          console.info("Platform runtime event received", event.type, event.payload);
        },
        onInvalidEvent(event, error) {
          console.warn("Rejected invalid platform runtime event", error, event);
        }
      }),
    []
  );

  const handleTokenError = useCallback((error: unknown) => {
    setLoadError(error instanceof Error ? error : new Error("Unable to request an app token."));
    setRuntimeState("error");
  }, []);

  const appTokenProvider = useMemo(
    () =>
      new InMemoryAppTokenProvider({
        appId: documentTrackingAppId,
        requestToken: issueAppToken,
        onTokenUpdated: setAppTokenMetadata,
        onRefreshError: handleTokenError
      }),
    [handleTokenError]
  );

  useEffect(() => {
    let isActive = true;

    loadRemoteDocumentTrackingApp()
      .then((component) => {
        if (isActive) {
          setRemoteDocumentTrackingApp(() => component);
        }
      })
      .catch((error: unknown) => {
        if (isActive) {
          setLoadError(error instanceof Error ? error : new Error("Unable to load the document tracking module."));
          setRuntimeState("error");
        }
      });

    return () => {
      isActive = false;
    };
  }, []);

  useEffect(() => {
    const controller = new AbortController();

    appTokenProvider
      .start(controller.signal)
      .catch((error: unknown) => {
        if (!controller.signal.aborted) {
          handleTokenError(error);
        }
      });

    return () => {
      controller.abort();
      appTokenProvider.stop();
    };
  }, [appTokenProvider, handleTokenError]);

  useEffect(() => {
    const controller = new AbortController();

    getCurrentUser(controller.signal)
      .then(setCurrentUser)
      .catch((error: unknown) => {
        if (!controller.signal.aborted) {
          setLoadError(error instanceof Error ? error : new Error("Unable to load the platform user context."));
          setRuntimeState("error");
        }
      });

    return () => controller.abort();
  }, []);

  useEffect(() => {
    const unsubscribeReady = eventBus.subscribe("REMOTE_MODULE_READY", () => {
      setRuntimeState("ready");
    });
    const unsubscribeError = eventBus.subscribe("REMOTE_MODULE_ERROR", (event) => {
      setRuntimeState("error");
      setLoadError(new Error(event.payload.message));
    });
    const unsubscribeRecordOpen = eventBus.subscribe("RECORD_OPEN_REQUESTED", (event) => {
      if (event.payload.route) {
        navigate(event.payload.route);
      }
    });

    return () => {
      unsubscribeReady();
      unsubscribeError();
      unsubscribeRecordOpen();
    };
  }, [eventBus, navigate]);

  const notifySuccess = useCallback(
    (message: string, options?: { title?: string }) => {
      eventBus.emit({
        type: "SHELL_NOTIFY_SUCCESS",
        payload: {
          appKey: "document-tracking",
          message,
          title: options?.title
        }
      });
    },
    [eventBus]
  );

  const notifyError = useCallback(
    (message: string, options?: { title?: string }) => {
      eventBus.emit({
        type: "SHELL_NOTIFY_ERROR",
        payload: {
          appKey: "document-tracking",
          message,
          title: options?.title
        }
      });
    },
    [eventBus]
  );

  const openRecord = useCallback(
    (request: RecordOpenRequest) => {
      eventBus.emit({
        type: "RECORD_OPEN_REQUESTED",
        payload: request
      });
    },
    [eventBus]
  );

  const getAppToken = useCallback(
    () => appTokenProvider.getAppToken(),
    [appTokenProvider]
  );

  const platformContext = useMemo<PlatformRuntimeContext | undefined>(() => {
    if (!currentUser || !appTokenMetadata) {
      return undefined;
    }

    const businessUnit =
      currentUser.businessUnits.find((unit) => unit.id === appTokenMetadata.businessUnitId) ?? null;
    const tokenTeamIds = new Set(appTokenMetadata.teamIds);

    return {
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
        id: documentTrackingAppId,
        appKey: "document-tracking",
        name: "Document Tracking",
        version: "1.0.0",
        remoteEntryUrl: documentTrackingRemoteEntryUrl,
        moduleScope: "documentTracking",
        exposedModule: "./DocumentTrackingApp",
        apiBaseUrl: documentTrackingApiBaseUrl,
        runningInsidePlatform: true
      },
      permissions: appTokenMetadata.permissions,
      getAppToken,
      notifications: {
        success: notifySuccess,
        error: notifyError
      },
      navigation: {
        navigateTo(route) {
          navigate(route);
        },
        openRecord
      },
      eventBus
    };
  }, [
    appTokenMetadata,
    currentUser,
    eventBus,
    getAppToken,
    navigate,
    notifyError,
    notifySuccess,
    openRecord
  ]);

  if (loadError) {
    return (
      <section className="remote-module-state" role="alert">
        <h1>Document Tracking unavailable</h1>
        <p>{loadError.message}</p>
      </section>
    );
  }

  if (!RemoteDocumentTrackingApp || !platformContext) {
    return (
      <section className="remote-module-state" aria-busy="true">
        <h1>Loading Document Tracking</h1>
        <p>Preparing the remote module and platform runtime context.</p>
      </section>
    );
  }

  return (
    <RemoteModuleBoundary moduleName="Document Tracking">
      <div className="remote-module-runtime-shell" data-runtime-state={runtimeState}>
        <RemoteDocumentTrackingApp platformContext={platformContext} />
      </div>
    </RemoteModuleBoundary>
  );
}
