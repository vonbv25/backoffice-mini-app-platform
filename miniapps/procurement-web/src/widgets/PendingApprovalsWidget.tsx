import { useEffect, useState } from "react";
import {
  getPendingApprovalsWidgetData,
  type PendingApprovalsWidgetData
} from "../lib/procurementApi";
import type { WidgetRuntimeContext } from "../runtime/platformRuntime";
import "../styles.css";

export type ProcurementWidgetProps = {
  widgetContext: WidgetRuntimeContext;
};

export function PendingApprovalsWidget({ widgetContext }: ProcurementWidgetProps) {
  const [data, setData] = useState<PendingApprovalsWidgetData>();
  const [errorMessage, setErrorMessage] = useState<string>();

  useEffect(() => {
    const controller = new AbortController();

    getPendingApprovalsWidgetData(
      widgetContext.app.apiBaseUrl,
      widgetContext.getAppToken,
      controller.signal
    )
      .then((response) => {
        setData(response);
        widgetContext.eventBus.emit({
          type: "REMOTE_MODULE_READY",
          payload: {
            appKey: widgetContext.app.appKey,
            moduleScope: widgetContext.widget.moduleScope,
            timestamp: new Date().toISOString()
          }
        });
      })
      .catch((error: unknown) => {
        if (controller.signal.aborted) {
          return;
        }

        const message = error instanceof Error ? error.message : "Unable to load pending approvals.";
        setErrorMessage(message);
        widgetContext.eventBus.emit({
          type: "REMOTE_MODULE_ERROR",
          payload: {
            appKey: widgetContext.app.appKey,
            moduleScope: widgetContext.widget.moduleScope,
            message
          }
        });
      });

    return () => controller.abort();
  }, [widgetContext]);

  if (errorMessage) {
    return <div className="procurement-widget-notice procurement-widget-error">{errorMessage}</div>;
  }

  if (!data) {
    return <div className="procurement-widget-notice">Loading approval queue...</div>;
  }

  return (
    <section className="procurement-widget">
      <div className="procurement-widget-summary">
        <span>Pending approvals</span>
        <strong>{data.count}</strong>
      </div>
      <div className="procurement-widget-list">
        {data.items.length > 0 ? (
          data.items.map((item) => (
            <button
              key={item.id}
              type="button"
              className="procurement-widget-row"
              onClick={() =>
                widgetContext.navigation.openRecord({
                  appKey: "procurement",
                  recordType: "purchase-request",
                  recordId: item.id,
                  route: `/apps/procurement/approvals`
                })
              }
            >
              <strong>{item.title}</strong>
              <span>
                {item.requestNumber} - {formatDate(item.submittedAt)}
              </span>
            </button>
          ))
        ) : (
          <div className="procurement-widget-empty">No submitted requests need approval.</div>
        )}
      </div>
    </section>
  );
}

function formatDate(value: string | null) {
  if (!value) {
    return "Not submitted";
  }

  return new Intl.DateTimeFormat(undefined, {
    month: "short",
    day: "numeric"
  }).format(new Date(value));
}

export default PendingApprovalsWidget;
