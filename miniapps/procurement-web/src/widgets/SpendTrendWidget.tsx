import { useEffect, useMemo, useState } from "react";
import {
  getProcurementSpendTrendWidgetData,
  type ProcurementSpendTrendWidgetData
} from "../lib/procurementApi";
import type { WidgetRuntimeContext } from "../runtime/platformRuntime";
import "../styles.css";

export type ProcurementWidgetProps = {
  widgetContext: WidgetRuntimeContext;
};

export function SpendTrendWidget({ widgetContext }: ProcurementWidgetProps) {
  const [data, setData] = useState<ProcurementSpendTrendWidgetData>();
  const [errorMessage, setErrorMessage] = useState<string>();

  useEffect(() => {
    const controller = new AbortController();

    getProcurementSpendTrendWidgetData(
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

        const message = error instanceof Error ? error.message : "Unable to load spend trend.";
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

  const chart = useMemo(() => data ? createTrendPath(data.points) : undefined, [data]);

  if (errorMessage) {
    return <div className="procurement-widget-notice procurement-widget-error">{errorMessage}</div>;
  }

  if (!data || !chart) {
    return <div className="procurement-widget-notice">Loading spend trend...</div>;
  }

  const total = data.points.reduce((sum, point) => sum + point.value, 0);

  return (
    <section className="procurement-widget procurement-chart-widget">
      <div className="procurement-widget-summary">
        <span>Spend trend</span>
        <strong>{formatCurrency(total)}</strong>
      </div>

      <svg className="procurement-line-chart" viewBox="0 0 360 180" role="img" aria-label="Recent monthly purchase request value trend">
        <path d="M24 24V150H340" fill="none" stroke="#cbd5e1" strokeWidth="2" />
        <path d={chart.areaPath} fill="url(#procurementSpendFill)" />
        <path d={chart.linePath} fill="none" stroke="#1d5fd8" strokeLinecap="round" strokeLinejoin="round" strokeWidth="4" />
        {chart.points.map((point) => (
          <g key={point.label}>
            <circle cx={point.x} cy={point.y} r="4.5" fill="#ffffff" stroke="#1d5fd8" strokeWidth="3" />
            <text x={point.x} y="170" textAnchor="middle" className="procurement-line-label">{point.label}</text>
          </g>
        ))}
        <defs>
          <linearGradient id="procurementSpendFill" x1="0" x2="0" y1="0" y2="1">
            <stop offset="0%" stopColor="#bfdbfe" stopOpacity="0.88" />
            <stop offset="100%" stopColor="#bfdbfe" stopOpacity="0" />
          </linearGradient>
        </defs>
      </svg>
    </section>
  );
}

function createTrendPath(points: { label: string; value: number }[]) {
  const width = 316;
  const startX = 24;
  const bottomY = 150;
  const topY = 26;
  const maxValue = Math.max(1, ...points.map((point) => point.value));
  const xStep = points.length > 1 ? width / (points.length - 1) : 0;

  const chartPoints = points.map((point, index) => ({
    label: point.label,
    value: point.value,
    x: startX + index * xStep,
    y: bottomY - (point.value / maxValue) * (bottomY - topY)
  }));
  const linePath = chartPoints.map((point, index) => `${index === 0 ? "M" : "L"}${point.x},${point.y}`).join(" ");
  const lastPoint = chartPoints[chartPoints.length - 1];
  const areaPath = `${linePath} L${lastPoint?.x ?? startX},${bottomY} L${startX},${bottomY} Z`;

  return { areaPath, linePath, points: chartPoints };
}

function formatCurrency(value: number) {
  return new Intl.NumberFormat(undefined, {
    style: "currency",
    currency: "USD",
    maximumFractionDigits: 0
  }).format(value);
}

export default SpendTrendWidget;
