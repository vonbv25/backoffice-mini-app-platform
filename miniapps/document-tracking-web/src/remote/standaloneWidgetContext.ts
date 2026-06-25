import type { PlatformRuntimeContext, WidgetRuntimeContext } from "../runtime/platformRuntime";

type DocumentWidgetKey = "document-status-summary" | "document-aging";

export function createStandaloneWidgetContext(
  platformContext: PlatformRuntimeContext,
  widgetKey: DocumentWidgetKey
): WidgetRuntimeContext {
  const isStatus = widgetKey === "document-status-summary";

  return {
    workspaceId: "standalone",
    workspaceWidgetId: widgetKey,
    config: {},
    currentUser: platformContext.currentUser,
    businessUnit: platformContext.businessUnit,
    app: platformContext.app,
    widget: {
      id: widgetKey,
      widgetId: widgetKey,
      widgetKey,
      name: isStatus ? "Document status summary" : "Document aging",
      description: isStatus
        ? "Counts documents by workflow status."
        : "Open documents grouped by age since receipt.",
      remoteEntryUrl: platformContext.app.remoteEntryUrl,
      moduleScope: platformContext.app.moduleScope,
      exposedModule: isStatus ? "./widgets/DocumentStatusSummary" : "./widgets/DocumentAging",
      requiredPermission: "document_tracking.view",
      configSchema: "{}"
    },
    permissions: platformContext.permissions,
    getAppToken: platformContext.getAppToken,
    notifications: platformContext.notifications,
    navigation: platformContext.navigation,
    eventBus: platformContext.eventBus
  };
}
