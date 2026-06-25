import { useEffect, useMemo, useState } from "react";
import {
  listPurchaseRequests,
  type PurchaseRequest
} from "../lib/procurementApi";
import type { PlatformRuntimeContext } from "../runtime/platformRuntime";

type OverviewPageProps = {
  platformContext: PlatformRuntimeContext;
};

export function OverviewPage({ platformContext }: OverviewPageProps) {
  const [requests, setRequests] = useState<PurchaseRequest[]>([]);
  const [isLoading, setIsLoading] = useState(true);
  const [errorMessage, setErrorMessage] = useState<string>();

  useEffect(() => {
    const controller = new AbortController();
    setIsLoading(true);
    setErrorMessage(undefined);

    listPurchaseRequests(platformContext.app.apiBaseUrl, platformContext.getAppToken, controller.signal)
      .then(setRequests)
      .catch((error: unknown) => {
        if (!controller.signal.aborted) {
          setErrorMessage(error instanceof Error ? error.message : "Unable to load purchase requests.");
        }
      })
      .finally(() => {
        if (!controller.signal.aborted) {
          setIsLoading(false);
        }
      });

    return () => controller.abort();
  }, [platformContext.app.apiBaseUrl, platformContext.getAppToken]);

  const metrics = useMemo(() => {
    const submitted = requests.filter((request) => request.status === "submitted");
    const approved = requests.filter((request) => request.status === "approved");
    const openValue = requests
      .filter((request) => request.status === "draft" || request.status === "submitted")
      .flatMap((request) => request.items)
      .reduce((total, item) => total + item.quantity * item.unitPrice, 0);

    return {
      openRequests: requests.filter((request) => request.status !== "approved" && request.status !== "rejected").length,
      pendingApprovals: submitted.length,
      approvedCount: approved.length,
      openValue
    };
  }, [requests]);

  const recentRequests = useMemo(
    () =>
      [...requests]
        .sort((left, right) => Date.parse(right.updatedAt) - Date.parse(left.updatedAt))
        .slice(0, 5),
    [requests]
  );

  return (
    <section className="procurement-page">
      <div className="procurement-control-center">
        <div>
          <span className="procurement-section-kicker">Mini-app overview</span>
          <h2>Procurement Control Center</h2>
          <p>
            Review purchase activity, approval pressure, and recent request movement for{" "}
            {platformContext.businessUnit?.name ?? "your business unit"}.
          </p>
        </div>
        <button
          className="procurement-primary-button"
          type="button"
          onClick={() => platformContext.navigation.navigateTo(`/apps/${platformContext.app.appKey}/requests`)}
        >
          Create Request
        </button>
      </div>

      {errorMessage ? <div className="procurement-notice procurement-notice-error">{errorMessage}</div> : null}

      <div className="procurement-kpi-grid" aria-busy={isLoading}>
        <KpiCard title="Open Requests" value={metrics.openRequests.toString()} detail={formatCurrency(metrics.openValue)} />
        <KpiCard title="Pending Approvals" value={metrics.pendingApprovals.toString()} detail="Needs action" />
        <KpiCard title="Approved" value={metrics.approvedCount.toString()} detail="Completed requests" />
      </div>

      <div className="procurement-panel">
        <div className="procurement-panel-heading">
          <div>
            <h2>Recent Purchase Requests</h2>
            <p>Latest procurement records in this mini-app content area.</p>
          </div>
        </div>

        {isLoading ? <p>Loading recent requests...</p> : null}

        {!isLoading && recentRequests.length === 0 ? (
          <p>No purchase requests yet. Create the first draft from the Purchase Requests page.</p>
        ) : null}

        {recentRequests.length > 0 ? (
          <div className="procurement-list">
            {recentRequests.map((request) => (
              <div className="procurement-list-row" key={request.id}>
                <div>
                  <strong>{request.requestNumber} - {request.title}</strong>
                  <span>{request.description || "No description provided."}</span>
                </div>
                <StatusPill status={request.status} />
              </div>
            ))}
          </div>
        ) : null}
      </div>
    </section>
  );
}

function KpiCard({ title, value, detail }: { title: string; value: string; detail: string }) {
  return (
    <article className="procurement-kpi-card">
      <span>{title}</span>
      <strong>{value}</strong>
      <small>{detail}</small>
    </article>
  );
}

function StatusPill({ status }: { status: PurchaseRequest["status"] }) {
  return <span className={`procurement-status procurement-status-${status}`}>{status}</span>;
}

function formatCurrency(value: number) {
  return new Intl.NumberFormat("en-PH", {
    currency: "PHP",
    maximumFractionDigits: 0,
    style: "currency"
  }).format(value);
}
