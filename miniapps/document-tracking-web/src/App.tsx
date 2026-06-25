import { documentTrackingApiBaseUrl } from "./lib/documentApi";
import { DocumentTrackingApp, type PlatformRuntimeContext } from "./remote/DocumentTrackingApp";
import { createPlatformEventBus } from "./runtime/platformRuntime";

const standaloneEventBus = createPlatformEventBus({
  onEvent(event) {
    console.info("Standalone document tracking runtime event", event.type, event.payload);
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
    id: "07000000-0000-0000-0000-000000000002",
    appKey: "document-tracking",
    name: "Document Tracking",
    version: "1.0.0",
    remoteEntryUrl: "http://127.0.0.1:5175/remoteEntry.js",
    moduleScope: "documentTracking",
    exposedModule: "./DocumentTrackingApp",
    apiBaseUrl: documentTrackingApiBaseUrl,
    runningInsidePlatform: false
  },
  permissions: [
    "document_tracking.view",
    "document_tracking.create_document",
    "document_tracking.update_document"
  ],
  getAppToken() {
    return Promise.resolve("local-preview-app-token");
  },
  notifications: {
    success(message, options) {
      standaloneEventBus.emit({
        type: "SHELL_NOTIFY_SUCCESS",
        payload: {
          appKey: "document-tracking",
          message,
          title: options?.title
        }
      });
    },
    error(message, options) {
      standaloneEventBus.emit({
        type: "SHELL_NOTIFY_ERROR",
        payload: {
          appKey: "document-tracking",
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
  return <DocumentTrackingApp platformContext={standalonePlatformContext} />;
}
