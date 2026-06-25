import { useEffect, useMemo, useState } from "react";
import { listDocuments, type DocumentRecord } from "../lib/documentApi";
import type { PlatformRuntimeContext } from "../runtime/platformRuntime";
import { createStandaloneWidgetContext } from "../remote/standaloneWidgetContext";
import { DocumentAgingWidget } from "../widgets/DocumentAgingWidget";
import { DocumentStatusSummaryWidget } from "../widgets/DocumentStatusSummaryWidget";

type DashboardPageProps = {
  platformContext: PlatformRuntimeContext;
};

export function DashboardPage({ platformContext }: DashboardPageProps) {
  const [documents, setDocuments] = useState<DocumentRecord[]>([]);
  const [errorMessage, setErrorMessage] = useState<string>();

  useEffect(() => {
    const controller = new AbortController();

    listDocuments(platformContext.app.apiBaseUrl, platformContext.getAppToken, controller.signal)
      .then(setDocuments)
      .catch((error: unknown) => {
        if (!controller.signal.aborted) {
          setErrorMessage(error instanceof Error ? error.message : "Unable to load dashboard documents.");
        }
      });

    return () => controller.abort();
  }, [platformContext.app.apiBaseUrl, platformContext.getAppToken]);

  const metrics = useMemo(() => {
    const openCount = documents.filter((document) => !["approved", "rejected", "archived"].includes(document.status)).length;
    const dueSoonCount = documents.filter((document) => {
      if (!document.dueAt || ["approved", "rejected", "archived"].includes(document.status)) {
        return false;
      }

      const daysUntilDue = (new Date(document.dueAt).getTime() - Date.now()) / 86_400_000;
      return daysUntilDue <= 7;
    }).length;

    return {
      total: documents.length,
      openCount,
      dueSoonCount,
      closedCount: documents.length - openCount
    };
  }, [documents]);

  return (
    <section className="document-page">
      <div className="document-control-center">
        <div>
          <span className="document-section-kicker">Live register</span>
          <h2>Document command center</h2>
          <p>Monitor document status, aging pressure, and review readiness for the current business unit.</p>
        </div>
        <div className="document-control-actions">
          <a className="document-primary-button" href={platformContext.app.runningInsidePlatform ? "/apps/document-tracking/documents" : "/documents"}>
            New document
          </a>
        </div>
      </div>

      {errorMessage ? <div className="document-notice document-notice-error">{errorMessage}</div> : null}

      <div className="document-kpi-grid">
        <article className="document-kpi-card">
          <span>Total documents</span>
          <strong>{metrics.total}</strong>
          <small>In the current business unit</small>
        </article>
        <article className="document-kpi-card">
          <span>Open work</span>
          <strong>{metrics.openCount}</strong>
          <small>Received or in review</small>
        </article>
        <article className="document-kpi-card">
          <span>Due soon</span>
          <strong>{metrics.dueSoonCount}</strong>
          <small>Due within seven days</small>
        </article>
        <article className="document-kpi-card">
          <span>Closed</span>
          <strong>{metrics.closedCount}</strong>
          <small>Approved, rejected, or archived</small>
        </article>
      </div>

      <div className="document-widget-preview-grid">
        <DocumentStatusSummaryWidget
          widgetContext={createStandaloneWidgetContext(platformContext, "document-status-summary")}
        />
        <DocumentAgingWidget
          widgetContext={createStandaloneWidgetContext(platformContext, "document-aging")}
        />
      </div>
    </section>
  );
}
