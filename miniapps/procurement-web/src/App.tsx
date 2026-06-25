import { procurementApiBaseUrl } from "./lib/procurementApi";
import { ProcurementApp, type PlatformRuntimeContext } from "./remote/ProcurementApp";
import { createPlatformEventBus } from "./runtime/platformRuntime";

const standaloneEventBus = createPlatformEventBus({
  onEvent(event) {
    console.info("Standalone platform runtime event", event.type, event.payload);
  },
  onInvalidEvent(event, error) {
    console.warn("Rejected standalone platform runtime event", error, event);
  }
});

const standalonePlatformContext: PlatformRuntimeContext = {
  currentUser: {
    userId: "local-preview-user",
    email: "preview@local.backoffice",
    displayName: "Local Preview User",
    roles: ["local-preview"],
    teams: []
  },
  businessUnit: {
    id: "local-preview-business-unit",
    code: "LOCAL",
    name: "Local Preview"
  },
  app: {
    id: "07000000-0000-0000-0000-000000000001",
    appKey: "procurement",
    name: "Procurement",
    version: "1.0.0",
    remoteEntryUrl: "http://127.0.0.1:5174/remoteEntry.js",
    moduleScope: "procurement",
    exposedModule: "./App",
    apiBaseUrl: procurementApiBaseUrl,
    runningInsidePlatform: false
  },
  permissions: ["procurement.view", "procurement.create_request", "procurement.approve_request"],
  getAppToken() {
    return Promise.resolve("local-preview-app-token");
  },
  notifications: {
    success(message, options) {
      standaloneEventBus.emit({
        type: "SHELL_NOTIFY_SUCCESS",
        payload: {
          appKey: "procurement",
          message,
          title: options?.title
        }
      });
    },
    error(message, options) {
      standaloneEventBus.emit({
        type: "SHELL_NOTIFY_ERROR",
        payload: {
          appKey: "procurement",
          message,
          title: options?.title
        }
      });
    }
  },
  navigation: {
    navigateTo(route) {
      window.history.pushState(null, "", route);
      window.dispatchEvent(new PopStateEvent("popstate"));
    },
    openRecord(request) {
      standaloneEventBus.emit({
        type: "RECORD_OPEN_REQUESTED",
        payload: request
      });
    }
  },
  eventBus: standaloneEventBus
};

export default function App() {
  return <ProcurementApp platformContext={standalonePlatformContext} />;
}
