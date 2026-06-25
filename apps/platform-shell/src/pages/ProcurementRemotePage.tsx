import { useCallback, useEffect, useMemo, useState, type ComponentType } from "react";
import { useNavigate } from "react-router-dom";
import type { ProcurementAppProps } from "procurementWeb/ProcurementApp";
import { RemoteModuleBoundary } from "../components/RemoteModuleBoundary";
import { getCurrentUser, issueAppToken, type CurrentUserContext } from "../lib/platformApi";
import { procurementApiBaseUrl, procurementRemoteEntryUrl } from "../lib/procurementModule";
import { InMemoryAppTokenProvider, type AppTokenMetadata } from "../runtime/appTokenProvider";
import {
  createPlatformEventBus,
  type PlatformRuntimeContext,
  type RecordOpenRequest
} from "../runtime/platformRuntime";

type ProcurementRemoteModule = {
  ProcurementApp?: ComponentType<ProcurementAppProps>;
  default?: ComponentType<ProcurementAppProps> | { ProcurementApp?: ComponentType<ProcurementAppProps> };
};

type RemoteRuntimeState = "loading" | "ready" | "error";

const procurementAppId = "07000000-0000-0000-0000-000000000001";

async function loadRemoteProcurementApp() {
  const moduleExports = (await import("procurementWeb/ProcurementApp")) as
    | ProcurementRemoteModule
    | ComponentType<ProcurementAppProps>;
  const directExport = typeof moduleExports === "function" ? moduleExports : undefined;
  const namedExport = typeof moduleExports === "function" ? undefined : moduleExports.ProcurementApp;
  const defaultExport = typeof moduleExports === "function" ? undefined : moduleExports.default;
  const component =
    directExport ??
    namedExport ??
    (typeof defaultExport === "function" ? defaultExport : defaultExport?.ProcurementApp);

  if (!component) {
    throw new Error("The procurement remote did not expose a ProcurementApp component.");
  }

  return component;
}

export function ProcurementRemotePage() {
  const navigate = useNavigate();
  const [RemoteProcurementApp, setRemoteProcurementApp] =
    useState<ComponentType<ProcurementAppProps>>();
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
        appId: procurementAppId,
        requestToken: issueAppToken,
        onTokenUpdated: setAppTokenMetadata,
        onRefreshError: handleTokenError
      }),
    [handleTokenError]
  );

  useEffect(() => {
    let isActive = true;

    loadRemoteProcurementApp()
      .then((component) => {
        if (isActive) {
          setRemoteProcurementApp(() => component);
        }
      })
      .catch((error: unknown) => {
        if (isActive) {
          setLoadError(error instanceof Error ? error : new Error("Unable to load the procurement module."));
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
    const unsubscribeSuccess = eventBus.subscribe("SHELL_NOTIFY_SUCCESS", (event) => {
      console.info("Remote module notification", event.payload.title ?? "Success", event.payload.message);
    });
    const unsubscribeNotifyError = eventBus.subscribe("SHELL_NOTIFY_ERROR", (event) => {
      console.warn("Remote module notification", event.payload.title ?? "Error", event.payload.message);
    });
    const unsubscribeRecordOpen = eventBus.subscribe("RECORD_OPEN_REQUESTED", (event) => {
      if (event.payload.route) {
        navigate(event.payload.route);
      }
    });

    return () => {
      unsubscribeReady();
      unsubscribeError();
      unsubscribeSuccess();
      unsubscribeNotifyError();
      unsubscribeRecordOpen();
    };
  }, [eventBus, navigate]);

  const notifySuccess = useCallback(
    (message: string, options?: { title?: string }) => {
      eventBus.emit({
        type: "SHELL_NOTIFY_SUCCESS",
        payload: {
          appKey: "procurement",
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
          appKey: "procurement",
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
        id: procurementAppId,
        appKey: "procurement",
        name: "Procurement",
        version: "1.0.0",
        remoteEntryUrl: procurementRemoteEntryUrl,
        moduleScope: "procurement",
        exposedModule: "./App",
        apiBaseUrl: procurementApiBaseUrl,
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
        <h1>Procurement unavailable</h1>
        <p>{loadError.message}</p>
      </section>
    );
  }

  if (!RemoteProcurementApp || !platformContext) {
    return (
      <section className="remote-module-state" aria-busy="true">
        <h1>Loading Procurement</h1>
        <p>Preparing the remote module and platform runtime context.</p>
      </section>
    );
  }

  return (
    <RemoteModuleBoundary moduleName="Procurement">
      <div className="remote-module-runtime-shell" data-runtime-state={runtimeState}>
        <RemoteProcurementApp platformContext={platformContext} />
      </div>
    </RemoteModuleBoundary>
  );
}
