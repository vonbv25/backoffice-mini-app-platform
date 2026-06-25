import { useCallback, useEffect, useMemo, useState } from "react";
import {
  approvePurchaseRequest,
  listPurchaseRequests,
  rejectPurchaseRequest,
  type PurchaseRequest
} from "../lib/procurementApi";
import type { PlatformRuntimeContext } from "../runtime/platformRuntime";

type PendingApprovalsPageProps = {
  platformContext: PlatformRuntimeContext;
};

export function PendingApprovalsPage({ platformContext }: PendingApprovalsPageProps) {
  const [requests, setRequests] = useState<PurchaseRequest[]>([]);
  const [commentsByRequestId, setCommentsByRequestId] = useState<Record<string, string>>({});
  const [isLoading, setIsLoading] = useState(true);
  const [actionKey, setActionKey] = useState<string>();
  const [errorMessage, setErrorMessage] = useState<string>();
  const [successMessage, setSuccessMessage] = useState<string>();

  const canApprove = platformContext.permissions.includes("procurement.approve_request");

  const loadRequests = useCallback(
    (signal?: AbortSignal) => {
      setIsLoading(true);
      setErrorMessage(undefined);

      return listPurchaseRequests(platformContext.app.apiBaseUrl, platformContext.getAppToken, signal)
        .then(setRequests)
        .catch((error: unknown) => {
          if (!signal?.aborted) {
            setErrorMessage(error instanceof Error ? error.message : "Unable to load pending approvals.");
          }
        })
        .finally(() => {
          if (!signal?.aborted) {
            setIsLoading(false);
          }
        });
    },
    [platformContext.app.apiBaseUrl, platformContext.getAppToken]
  );

  useEffect(() => {
    const controller = new AbortController();
    void loadRequests(controller.signal);
    return () => controller.abort();
  }, [loadRequests]);

  const pendingRequests = useMemo(
    () =>
      requests
        .filter((request) => request.status === "submitted")
        .sort((left, right) => Date.parse(left.submittedAt ?? left.updatedAt) - Date.parse(right.submittedAt ?? right.updatedAt)),
    [requests]
  );

  const decide = async (request: PurchaseRequest, decision: "approve" | "reject") => {
    setActionKey(`${decision}:${request.id}`);
    setErrorMessage(undefined);
    setSuccessMessage(undefined);

    try {
      const comments = commentsByRequestId[request.id];
      const updatedRequest =
        decision === "approve"
          ? await approvePurchaseRequest(platformContext.app.apiBaseUrl, platformContext.getAppToken, request.id, comments)
          : await rejectPurchaseRequest(platformContext.app.apiBaseUrl, platformContext.getAppToken, request.id, comments);

      setRequests((currentRequests) =>
        currentRequests.map((currentRequest) =>
          currentRequest.id === updatedRequest.id ? updatedRequest : currentRequest
        )
      );
      setCommentsByRequestId((currentComments) => {
        const { [request.id]: _removed, ...remainingComments } = currentComments;
        return remainingComments;
      });
      setSuccessMessage(`${updatedRequest.requestNumber} was ${updatedRequest.status}.`);
      platformContext.notifications.success(`${updatedRequest.requestNumber} was ${updatedRequest.status}.`, {
        title: "Approval updated"
      });
    } catch (error: unknown) {
      const message = error instanceof Error ? error.message : `Unable to ${decision} purchase request.`;
      setErrorMessage(message);
      platformContext.notifications.error(message, { title: "Approval action failed" });
    } finally {
      setActionKey(undefined);
    }
  };

  return (
    <section className="procurement-page">
      <div className="procurement-page-heading">
        <span className="procurement-section-kicker">Approval queue</span>
        <h2>Pending Approvals</h2>
        <p>Approve or reject submitted purchase requests using your platform-issued app token.</p>
      </div>

      {errorMessage ? <div className="procurement-notice procurement-notice-error">{errorMessage}</div> : null}
      {successMessage ? <div className="procurement-notice procurement-notice-success">{successMessage}</div> : null}

      <div className="procurement-panel">
        <div className="procurement-panel-heading">
          <div>
            <h2>Requests waiting for action</h2>
            <p>{isLoading ? "Loading approvals..." : `${pendingRequests.length} submitted requests`}</p>
          </div>
          <button
            className="procurement-secondary-button"
            type="button"
            onClick={() => void loadRequests()}
            disabled={isLoading}
          >
            Refresh
          </button>
        </div>

        {!canApprove ? (
          <div className="procurement-notice procurement-notice-warning">
            You do not have permission to approve or reject purchase requests.
          </div>
        ) : null}

        {!isLoading && pendingRequests.length === 0 ? (
          <p>No pending approvals yet.</p>
        ) : null}

        {pendingRequests.length > 0 ? (
          <div className="procurement-list">
            {pendingRequests.map((request) => (
              <article className="procurement-approval-card" key={request.id}>
                <div className="procurement-request-card-main">
                  <div>
                    <strong>{request.requestNumber} - {request.title}</strong>
                    <span>{request.description || "No description provided."}</span>
                  </div>
                  <span className="procurement-status procurement-status-submitted">submitted</span>
                </div>
                <div className="procurement-request-meta">
                  <span>{request.items.length} items</span>
                  <span>{formatCurrency(getRequestTotal(request))}</span>
                  <span>Submitted {formatDate(request.submittedAt ?? request.updatedAt)}</span>
                </div>
                <label className="procurement-field">
                  <span>Decision comments</span>
                  <textarea
                    value={commentsByRequestId[request.id] ?? ""}
                    onChange={(event) =>
                      setCommentsByRequestId((currentComments) => ({
                        ...currentComments,
                        [request.id]: event.target.value
                      }))
                    }
                    placeholder="Optional approval or rejection notes"
                    disabled={!canApprove || actionKey?.endsWith(request.id)}
                  />
                </label>
                <div className="procurement-action-row">
                  <button
                    className="procurement-primary-button"
                    type="button"
                    onClick={() => void decide(request, "approve")}
                    disabled={!canApprove || Boolean(actionKey)}
                  >
                    {actionKey === `approve:${request.id}` ? "Approving..." : "Approve"}
                  </button>
                  <button
                    className="procurement-danger-button"
                    type="button"
                    onClick={() => void decide(request, "reject")}
                    disabled={!canApprove || Boolean(actionKey)}
                  >
                    {actionKey === `reject:${request.id}` ? "Rejecting..." : "Reject"}
                  </button>
                </div>
              </article>
            ))}
          </div>
        ) : null}
      </div>
    </section>
  );
}

function getRequestTotal(request: PurchaseRequest) {
  return request.items.reduce((total, item) => total + item.quantity * item.unitPrice, 0);
}

function formatCurrency(value: number) {
  return new Intl.NumberFormat("en-PH", {
    currency: "PHP",
    maximumFractionDigits: 0,
    style: "currency"
  }).format(value);
}

function formatDate(value: string) {
  return new Intl.DateTimeFormat("en-PH", {
    day: "2-digit",
    month: "short"
  }).format(new Date(value));
}
