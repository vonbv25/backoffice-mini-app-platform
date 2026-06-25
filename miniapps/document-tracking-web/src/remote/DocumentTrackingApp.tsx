import { useEffect, type ComponentType } from "react";
import { Navigate, Route, Routes } from "react-router-dom";
import { DocumentMiniAppLayout } from "../components/DocumentMiniAppLayout";
import { DashboardPage } from "../pages/DashboardPage";
import { DocumentsPage } from "../pages/DocumentsPage";
import { ReportsPage } from "../pages/ReportsPage";
import type { PlatformRuntimeContext, WidgetRuntimeContext } from "../runtime/platformRuntime";
import { DocumentAgingWidget } from "../widgets/DocumentAgingWidget";
import { DocumentStatusSummaryWidget } from "../widgets/DocumentStatusSummaryWidget";
import { createStandaloneWidgetContext } from "./standaloneWidgetContext";
import "../styles.css";

export type DocumentTrackingAppProps = {
  platformContext: PlatformRuntimeContext;
};

export type { PlatformRuntimeContext };

export const DocumentTrackingApp: ComponentType<DocumentTrackingAppProps> = ({ platformContext }) => {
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
      <Route element={<DocumentMiniAppLayout platformContext={platformContext} />}>
        <Route index element={<DashboardPage platformContext={platformContext} />} />
        <Route path="documents" element={<DocumentsPage platformContext={platformContext} />} />
        <Route path="review" element={<DocumentsPage platformContext={platformContext} mode="review" />} />
        <Route
          path="widgets/document-status-summary"
          element={
            <DocumentStatusSummaryWidget
              widgetContext={createStandaloneWidgetContext(platformContext, "document-status-summary")}
            />
          }
        />
        <Route
          path="widgets/document-aging"
          element={
            <DocumentAgingWidget
              widgetContext={createStandaloneWidgetContext(platformContext, "document-aging")}
            />
          }
        />
        <Route path="reports" element={<ReportsPage platformContext={platformContext} />} />
        <Route path="*" element={<Navigate to={overviewRoute} replace />} />
      </Route>
    </Routes>
  );
};

export type { WidgetRuntimeContext };

export default DocumentTrackingApp;
