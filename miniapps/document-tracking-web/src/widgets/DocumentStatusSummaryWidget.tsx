import { useEffect, useMemo, useState } from "react";
import {
  getDocumentStatusWidgetData,
  type ChartSegment,
  type DocumentStatusWidgetData
} from "../lib/documentApi";
import type { WidgetRuntimeContext } from "../runtime/platformRuntime";
import "../styles.css";

export type DocumentWidgetProps = {
  widgetContext: WidgetRuntimeContext;
};

const segmentColors: Record<string, string> = {
  received: "#0284c7",
  in_review: "#7c3aed",
  approved: "#0f766e",
  rejected: "#dc2626",
  archived: "#64748b"
};

export function DocumentStatusSummaryWidget({ widgetContext }: DocumentWidgetProps) {
  const [data, setData] = useState<DocumentStatusWidgetData>();
  const [errorMessage, setErrorMessage] = useState<string>();

  useEffect(() => {
    const controller = new AbortController();

    getDocumentStatusWidgetData(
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

        const message = error instanceof Error ? error.message : "Unable to load document status.";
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

  const arcs = useMemo(() => data ? createDonutArcs(data.segments, data.total) : [], [data]);

  if (errorMessage) {
    return <div className="document-widget-notice document-widget-error">{errorMessage}</div>;
  }

  if (!data) {
    return <div className="document-widget-notice">Loading document status...</div>;
  }

  return (
    <section className="document-widget">
      <div className="document-widget-heading">
        <div>
          <span>Document status</span>
          <strong>{data.total}</strong>
        </div>
        <small>Total documents</small>
      </div>

      <div className="document-donut-layout">
        <svg className="document-donut" viewBox="0 0 120 120" role="img" aria-label="Document status summary chart">
          <circle cx="60" cy="60" r="42" fill="none" stroke="#e2e8f0" strokeWidth="16" />
          {arcs.map((arc) => (
            <circle
              key={arc.key}
              cx="60"
              cy="60"
              r="42"
              fill="none"
              stroke={segmentColors[arc.key] ?? "#0284c7"}
              strokeWidth="16"
              strokeLinecap="round"
              strokeDasharray={`${arc.length} ${arc.remainder}`}
              strokeDashoffset={arc.offset}
              transform="rotate(-90 60 60)"
            />
          ))}
          <text x="60" y="58" textAnchor="middle" className="document-donut-total">{data.total}</text>
          <text x="60" y="74" textAnchor="middle" className="document-donut-label">docs</text>
        </svg>

        <div className="document-widget-legend">
          {data.segments.map((segment) => (
            <div key={segment.key} className="document-legend-row">
              <span style={{ backgroundColor: segmentColors[segment.key] ?? "#0284c7" }} />
              <strong>{segment.label}</strong>
              <em>{segment.count}</em>
            </div>
          ))}
        </div>
      </div>
    </section>
  );
}

function createDonutArcs(segments: ChartSegment[], total: number) {
  if (total <= 0) {
    return [];
  }

  const circumference = 2 * Math.PI * 42;
  let offset = 0;

  return segments
    .filter((segment) => segment.count > 0)
    .map((segment) => {
      const length = (segment.count / total) * circumference;
      const arc = {
        key: segment.key,
        length,
        remainder: circumference - length,
        offset: -offset
      };
      offset += length;
      return arc;
    });
}

export default DocumentStatusSummaryWidget;
