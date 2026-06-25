import { createStandaloneWidgetContext } from "../remote/standaloneWidgetContext";
import type { PlatformRuntimeContext } from "../runtime/platformRuntime";
import { DocumentAgingWidget } from "../widgets/DocumentAgingWidget";
import { DocumentStatusSummaryWidget } from "../widgets/DocumentStatusSummaryWidget";

type ReportsPageProps = {
  platformContext: PlatformRuntimeContext;
};

export function ReportsPage({ platformContext }: ReportsPageProps) {
  return (
    <section className="document-page">
      <div className="document-panel">
        <div className="document-panel-heading">
          <div>
            <span className="document-section-kicker">Reports</span>
            <h2>Document flow analytics</h2>
          </div>
        </div>
        <p className="document-muted-copy">
          These same graph widgets are exposed to the Platform workspace builder and can be placed alongside other mini-app widgets.
        </p>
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
