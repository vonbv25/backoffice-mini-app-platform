import { useEffect, useState } from "react";
import {
  getProcurementRequestStatusWidgetData,
  type ProcurementRequestStatusWidgetData,
  type PurchaseRequestStatus
} from "../lib/procurementApi";
import type { WidgetRuntimeContext } from "../runtime/platformRuntime";
import "../styles.css";

export type ProcurementWidgetProps = {
  widgetContext: WidgetRuntimeContext;
};

const statusColors: Record<PurchaseRequestStatus, string> = {
  draft: "#64748b",
  submitted: "#d97706",
  approved: "#047857",
  rejected: "#b91c1c"
};

export function RequestStatusWidget({ widgetContext }: ProcurementWidgetProps) {
  const [data, setData] = useState<ProcurementRequestStatusWidgetData>();
  const [errorMessage, setErrorMessage] = useState<string>();

  useEffect(() => {
    const controller = new AbortController();

    getProcurementRequestStatusWidgetData(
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

        const message = error instanceof Error ? error.message : "Unable to load request status.";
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
    return <div className="procurement-widget-notice">Loading request status...</div>;
  }

  return (
    <section className="procurement-widget procurement-chart-widget">
      <div className="procurement-widget-summary">
        <span>Request status</span>
        <strong>{data.total}</strong>
      </div>

      <div className="procurement-stacked-bar" role="img" aria-label="Purchase requests by status">
        {data.segments.map((segment) => (
          <span
            key={segment.key}
            style={{
              width: `${data.total > 0 ? (segment.count / data.total) * 100 : 0}%`,
              backgroundColor: statusColors[segment.key]
            }}
            title={`${segment.label}: ${segment.count}`}
          />
        ))}
      </div>

      <div className="procurement-chart-legend">
        {data.segments.map((segment) => (
          <div key={segment.key} className="procurement-chart-legend-row">
            <span style={{ backgroundColor: statusColors[segment.key] }} />
            <strong>{segment.label}</strong>
            <em>{segment.count}</em>
          </div>
        ))}
      </div>
    </section>
  );
}

export default RequestStatusWidget;
