import { useEffect, useMemo, useState } from "react";
import {
  getDocumentAgingWidgetData,
  type DocumentAgingWidgetData
} from "../lib/documentApi";
import type { WidgetRuntimeContext } from "../runtime/platformRuntime";
import "../styles.css";

export type DocumentWidgetProps = {
  widgetContext: WidgetRuntimeContext;
};

export function DocumentAgingWidget({ widgetContext }: DocumentWidgetProps) {
  const [data, setData] = useState<DocumentAgingWidgetData>();
  const [errorMessage, setErrorMessage] = useState<string>();

  useEffect(() => {
    const controller = new AbortController();

    getDocumentAgingWidgetData(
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

        const message = error instanceof Error ? error.message : "Unable to load document aging.";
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

  const maxValue = useMemo(
    () => Math.max(1, ...(data?.points.map((point) => point.value) ?? [0])),
    [data]
  );

  if (errorMessage) {
    return <div className="document-widget-notice document-widget-error">{errorMessage}</div>;
  }

  if (!data) {
    return <div className="document-widget-notice">Loading document aging...</div>;
  }

  return (
    <section className="document-widget">
      <div className="document-widget-heading">
        <div>
          <span>Document aging</span>
          <strong>{data.points.reduce((sum, point) => sum + point.value, 0)}</strong>
        </div>
        <small>Open documents</small>
      </div>

      <div className="document-bar-chart" role="img" aria-label="Open documents grouped by age">
        {data.points.map((point) => (
          <div key={point.label} className="document-bar-column">
            <span>{point.value}</span>
            <div
              className="document-bar"
              style={{ height: `${Math.max(8, (point.value / maxValue) * 100)}%` }}
            />
            <small>{point.label}</small>
          </div>
        ))}
      </div>
    </section>
  );
}

export default DocumentAgingWidget;
