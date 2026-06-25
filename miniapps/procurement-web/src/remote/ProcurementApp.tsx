import { useEffect, type ComponentType } from "react";
import { Navigate, Route, Routes } from "react-router-dom";
import { MiniAppLayout } from "../components/MiniAppLayout";
import { OverviewPage } from "../pages/OverviewPage";
import { PendingApprovalsPage } from "../pages/PendingApprovalsPage";
import { PurchaseRequestsPage } from "../pages/PurchaseRequestsPage";
import { ReportsPage } from "../pages/ReportsPage";
import { SettingsPage } from "../pages/SettingsPage";
import { VendorsPage } from "../pages/VendorsPage";
import type { PlatformRuntimeContext, WidgetRuntimeContext } from "../runtime/platformRuntime";
import { MyPurchaseRequestsWidget } from "../widgets/MyPurchaseRequestsWidget";
import { PendingApprovalsWidget } from "../widgets/PendingApprovalsWidget";
import { RequestStatusWidget } from "../widgets/RequestStatusWidget";
import { SpendTrendWidget } from "../widgets/SpendTrendWidget";
import "../styles.css";

export type ProcurementAppProps = {
  platformContext: PlatformRuntimeContext;
};

export type { PlatformRuntimeContext };

export const ProcurementApp: ComponentType<ProcurementAppProps> = ({ platformContext }) => {
  const { app, eventBus, getAppToken } = platformContext;
  const overviewRoute = app.runningInsidePlatform ? `/apps/${app.appKey}` : "/";

  useEffect(() => {
    eventBus.emit({
      type: "REMOTE_MODULE_READY",
      payload: {
        appKey: app.appKey,
        moduleScope: app.moduleScope,
        timestamp: new Date().toISOString()
      }
    });
  }, [app.appKey, app.moduleScope, eventBus]);

  useEffect(() => {
    let isActive = true;

    getAppToken().catch((error: unknown) => {
      if (!isActive) {
        return;
      }

      eventBus.emit({
        type: "REMOTE_MODULE_ERROR",
        payload: {
          appKey: app.appKey,
          moduleScope: app.moduleScope,
          message: error instanceof Error ? error.message : "Unable to obtain an app token."
        }
      });
    });

    return () => {
      isActive = false;
    };
  }, [app.appKey, app.moduleScope, eventBus, getAppToken]);

  return (
    <Routes>
      <Route element={<MiniAppLayout platformContext={platformContext} />}>
        <Route index element={<OverviewPage platformContext={platformContext} />} />
        <Route path="requests" element={<PurchaseRequestsPage platformContext={platformContext} />} />
        <Route path="approvals" element={<PendingApprovalsPage platformContext={platformContext} />} />
        <Route
          path="widgets/pending-approvals"
          element={
            <PendingApprovalsWidget widgetContext={createStandaloneWidgetContext(platformContext, "pending-approvals")} />
          }
        />
        <Route
          path="widgets/my-purchase-requests"
          element={
            <MyPurchaseRequestsWidget widgetContext={createStandaloneWidgetContext(platformContext, "my-purchase-requests")} />
          }
        />
        <Route
          path="widgets/procurement-request-status"
          element={
            <RequestStatusWidget widgetContext={createStandaloneWidgetContext(platformContext, "procurement-request-status")} />
          }
        />
        <Route
          path="widgets/procurement-spend-trend"
          element={
            <SpendTrendWidget widgetContext={createStandaloneWidgetContext(platformContext, "procurement-spend-trend")} />
          }
        />
        <Route path="vendors" element={<VendorsPage />} />
        <Route path="reports" element={<ReportsPage />} />
        <Route path="settings" element={<SettingsPage platformContext={platformContext} />} />
        <Route path="*" element={<Navigate to={overviewRoute} replace />} />
      </Route>
    </Routes>
  );
};

function createStandaloneWidgetContext(
  platformContext: PlatformRuntimeContext,
  widgetKey:
    | "pending-approvals"
    | "my-purchase-requests"
    | "procurement-request-status"
    | "procurement-spend-trend"
): WidgetRuntimeContext {
  const metadataByKey = {
    "pending-approvals": {
      name: "Pending approvals",
      description: "Purchase requests waiting for approval.",
      exposedModule: "./widgets/PendingApprovals",
      requiredPermission: "procurement.approve_request"
    },
    "my-purchase-requests": {
      name: "My purchase requests",
      description: "Purchase requests created by the current user.",
      exposedModule: "./widgets/MyPurchaseRequests",
      requiredPermission: "procurement.view"
    },
    "procurement-request-status": {
      name: "Procurement request status",
      description: "Counts purchase requests by workflow status.",
      exposedModule: "./widgets/RequestStatus",
      requiredPermission: "procurement.view"
    },
    "procurement-spend-trend": {
      name: "Procurement spend trend",
      description: "Recent monthly purchase request value trend.",
      exposedModule: "./widgets/SpendTrend",
      requiredPermission: "procurement.view"
    }
  } satisfies Record<
    typeof widgetKey,
    { name: string; description: string; exposedModule: string; requiredPermission: string }
  >;
  const metadata = metadataByKey[widgetKey];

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
      name: metadata.name,
      description: metadata.description,
      remoteEntryUrl: platformContext.app.remoteEntryUrl,
      moduleScope: platformContext.app.moduleScope,
      exposedModule: metadata.exposedModule,
      requiredPermission: metadata.requiredPermission,
      configSchema: "{}"
    },
    permissions: platformContext.permissions,
    getAppToken: platformContext.getAppToken,
    notifications: platformContext.notifications,
    navigation: platformContext.navigation,
    eventBus: platformContext.eventBus
  };
}

export default ProcurementApp;
