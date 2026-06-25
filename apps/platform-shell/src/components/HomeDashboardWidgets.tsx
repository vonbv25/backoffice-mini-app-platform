import {
  dashboardActivity,
  dashboardNotifications,
  dashboardTasks,
  procurementSpendCategories,
  procurementSummaryMetrics
} from "../data/referenceDashboardData";
import { Icon } from "./Icon";
import { WidgetCard } from "./WidgetCard";

export function NotificationsWidget() {
  return (
    <WidgetCard title="Notifications" icon="bell">
      <div className="reference-new-badge">3 new</div>
      <div className="reference-list">
        {dashboardNotifications.map((item) => (
          <div className="reference-row" key={item.title}>
            <span className={`reference-row-icon reference-row-icon-${item.tone}`}>
              <Icon name={item.icon} size={18} />
            </span>
            <span className="reference-row-text">
              <strong>{item.title}</strong>
              <em>{item.meta}</em>
            </span>
            {item.unread ? <span className="reference-unread-dot" /> : <span className="reference-dot-spacer" />}
          </div>
        ))}
      </div>
      <button className="reference-link-button" type="button">
        View all notifications
      </button>
    </WidgetCard>
  );
}

export function RecentActivityWidget() {
  return (
    <WidgetCard title="Recent Activity" icon="wave">
      <div className="reference-list">
        {dashboardActivity.map((item, index) => (
          <div className="reference-row" key={item.title}>
            <span className={`reference-avatar reference-avatar-${index}`}>{item.initials}</span>
            <span className="reference-row-text">
              <strong>{item.title}</strong>
              <em>{item.meta}</em>
            </span>
          </div>
        ))}
      </div>
      <button className="reference-link-button" type="button">
        View all activity
      </button>
    </WidgetCard>
  );
}

export function InsightsWidget() {
  return (
    <WidgetCard title="Insights" icon="bulb">
      <div className="reference-metric-row">
        <div className="reference-metric reference-metric-first">
          <span>Total Spend (YTD)</span>
          <strong>$24.8M</strong>
          <em>up 12.5% <small>vs last year</small></em>
        </div>
        <div className="reference-metric">
          <span>Savings Achieved (YTD)</span>
          <strong>$2.47M</strong>
          <em>up 8.1% <small>vs last year</small></em>
        </div>
      </div>
      <div className="reference-chart-wrap">
        <div className="reference-chart-labels">
          <span>$30M</span>
          <span>$20M</span>
          <span>$10M</span>
          <span>$0</span>
        </div>
        <svg className="reference-line-chart" viewBox="0 0 520 136" aria-hidden="true">
          <path d="M0 20H520M0 55H520M0 90H520M0 125H520" stroke="#e5e7eb" strokeDasharray="4 5" />
          <path d="M0 100 L45 100 L90 95 L135 82 L180 85 L225 76 L270 69 L315 48 L360 50 L405 47 L450 38 L495 42 L520 36 L520 125 L0 125Z" fill="rgba(37,99,235,.10)" />
          <polyline points="0,100 45,100 90,95 135,82 180,85 225,76 270,69 315,48 360,50 405,47 450,38 495,42 520,36" fill="none" stroke="#2563eb" strokeLinecap="round" strokeWidth="3" />
        </svg>
        <div className="reference-months">
          <span>Jan</span>
          <span>Feb</span>
          <span>Mar</span>
          <span>Apr</span>
          <span>May</span>
          <span>Jun</span>
        </div>
      </div>
    </WidgetCard>
  );
}

export function TasksWidget() {
  return (
    <WidgetCard title="Tasks" icon="task">
      <div className="reference-tabs">
        <span className="active">My Tasks <b>7</b></span>
        <span>Overdue <b className="reference-red-text">2</b></span>
        <span>Completed</span>
      </div>
      <div>
        {dashboardTasks.map((item) => (
          <div className="reference-task-row" key={item.title}>
            <span className="reference-checkbox" />
            <span className="reference-row-text">
              <strong>{item.title}</strong>
              <em>{item.meta}</em>
            </span>
            <span className={`reference-pill reference-pill-${item.tone}`}>{item.priority}</span>
          </div>
        ))}
      </div>
      <button className="reference-link-button reference-task-link" type="button">
        View all tasks
      </button>
    </WidgetCard>
  );
}

export function ProcurementSummaryWidget() {
  return (
    <WidgetCard title="Procurement Summary" icon="cart" className="reference-widget-wide">
      <div className="reference-summary-metrics">
        {procurementSummaryMetrics.map((metric) => (
          <div className="reference-summary-metric" key={metric.label}>
            <span>{metric.label}</span>
            <strong>{metric.value}</strong>
            <em className={`reference-delta-${metric.tone}`}>{metric.delta}</em>
          </div>
        ))}
      </div>
      <div className="reference-spend-title">Top Spend Categories (YTD)</div>
      <div className="reference-bar-list">
        {procurementSpendCategories.map((category) => (
          <div className="reference-bar-row" key={category.label}>
            <span>{category.label}</span>
            <div className="reference-bar">
              <i style={{ width: category.width }} />
            </div>
            <b>{category.amount}</b>
          </div>
        ))}
      </div>
      <button className="reference-link-button" type="button">
        View procurement dashboard
      </button>
    </WidgetCard>
  );
}
