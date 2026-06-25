import { useCallback, useEffect, useMemo, useState, type FormEvent } from "react";
import {
  createPurchaseRequest,
  listPurchaseRequests,
  submitPurchaseRequest,
  type CreatePurchaseRequestItem,
  type PurchaseRequest
} from "../lib/procurementApi";
import type { PlatformRuntimeContext } from "../runtime/platformRuntime";

type PurchaseRequestsPageProps = {
  platformContext: PlatformRuntimeContext;
};

type ItemFormRow = CreatePurchaseRequestItem & {
  id: string;
};

const defaultItem = (): ItemFormRow => ({
  id: crypto.randomUUID(),
  description: "",
  quantity: 1,
  unitPrice: 0,
  currency: "PHP"
});

export function PurchaseRequestsPage({ platformContext }: PurchaseRequestsPageProps) {
  const [requests, setRequests] = useState<PurchaseRequest[]>([]);
  const [title, setTitle] = useState("");
  const [description, setDescription] = useState("");
  const [items, setItems] = useState<ItemFormRow[]>([defaultItem()]);
  const [isLoading, setIsLoading] = useState(true);
  const [isCreating, setIsCreating] = useState(false);
  const [submittingId, setSubmittingId] = useState<string>();
  const [errorMessage, setErrorMessage] = useState<string>();
  const [successMessage, setSuccessMessage] = useState<string>();

  const canCreate = platformContext.permissions.includes("procurement.create_request");

  const loadRequests = useCallback(
    (signal?: AbortSignal) => {
      setIsLoading(true);
      setErrorMessage(undefined);

      return listPurchaseRequests(platformContext.app.apiBaseUrl, platformContext.getAppToken, signal)
        .then(setRequests)
        .catch((error: unknown) => {
          if (!signal?.aborted) {
            setErrorMessage(error instanceof Error ? error.message : "Unable to load purchase requests.");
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

  const sortedRequests = useMemo(
    () => [...requests].sort((left, right) => Date.parse(right.updatedAt) - Date.parse(left.updatedAt)),
    [requests]
  );

  const resetForm = () => {
    setTitle("");
    setDescription("");
    setItems([defaultItem()]);
  };

  const handleCreate = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    setIsCreating(true);
    setErrorMessage(undefined);
    setSuccessMessage(undefined);

    try {
      const createdRequest = await createPurchaseRequest(
        platformContext.app.apiBaseUrl,
        platformContext.getAppToken,
        {
          title,
          description,
          items: items.map(({ id: _id, ...item }) => item)
        }
      );

      setRequests((currentRequests) => [createdRequest, ...currentRequests]);
      resetForm();
      setSuccessMessage(`${createdRequest.requestNumber} was created as a draft.`);
      platformContext.notifications.success(`${createdRequest.requestNumber} was created.`, {
        title: "Draft created"
      });
    } catch (error: unknown) {
      const message = error instanceof Error ? error.message : "Unable to create purchase request.";
      setErrorMessage(message);
      platformContext.notifications.error(message, { title: "Create request failed" });
    } finally {
      setIsCreating(false);
    }
  };

  const handleSubmitDraft = async (request: PurchaseRequest) => {
    setSubmittingId(request.id);
    setErrorMessage(undefined);
    setSuccessMessage(undefined);

    try {
      const submittedRequest = await submitPurchaseRequest(
        platformContext.app.apiBaseUrl,
        platformContext.getAppToken,
        request.id
      );
      setRequests((currentRequests) =>
        currentRequests.map((currentRequest) =>
          currentRequest.id === submittedRequest.id ? submittedRequest : currentRequest
        )
      );
      setSuccessMessage(`${submittedRequest.requestNumber} was submitted for approval.`);
      platformContext.notifications.success(`${submittedRequest.requestNumber} was submitted.`, {
        title: "Request submitted"
      });
    } catch (error: unknown) {
      const message = error instanceof Error ? error.message : "Unable to submit purchase request.";
      setErrorMessage(message);
      platformContext.notifications.error(message, { title: "Submit request failed" });
    } finally {
      setSubmittingId(undefined);
    }
  };

  const updateItem = (id: string, patch: Partial<CreatePurchaseRequestItem>) => {
    setItems((currentItems) =>
      currentItems.map((item) => (item.id === id ? { ...item, ...patch } : item))
    );
  };

  const removeItem = (id: string) => {
    setItems((currentItems) =>
      currentItems.length === 1 ? currentItems : currentItems.filter((item) => item.id !== id)
    );
  };

  return (
    <section className="procurement-page">
      <div className="procurement-page-heading">
        <span className="procurement-section-kicker">Procurement workflow</span>
        <h2>Purchase Requests</h2>
        <p>Create draft purchase requests, then submit them into the approval queue.</p>
      </div>

      {errorMessage ? <div className="procurement-notice procurement-notice-error">{errorMessage}</div> : null}
      {successMessage ? <div className="procurement-notice procurement-notice-success">{successMessage}</div> : null}

      <div className="procurement-grid procurement-grid-form">
        <form className="procurement-panel procurement-form-panel" onSubmit={handleCreate}>
          <div className="procurement-panel-heading">
            <div>
              <h2>Create request</h2>
              <p>Drafts stay editable until submitted for approval.</p>
            </div>
          </div>

          {!canCreate ? (
            <div className="procurement-notice procurement-notice-warning">
              You do not have permission to create purchase requests.
            </div>
          ) : null}

          <label className="procurement-field">
            <span>Title</span>
            <input
              value={title}
              onChange={(event) => setTitle(event.target.value)}
              placeholder="Laptop replacements"
              disabled={!canCreate || isCreating}
            />
          </label>

          <label className="procurement-field">
            <span>Description</span>
            <textarea
              value={description}
              onChange={(event) => setDescription(event.target.value)}
              placeholder="Why this purchase is needed"
              disabled={!canCreate || isCreating}
            />
          </label>

          <div className="procurement-form-section">
            <div className="procurement-form-section-header">
              <span>Items</span>
              <button
                className="procurement-secondary-button"
                type="button"
                onClick={() => setItems((currentItems) => [...currentItems, defaultItem()])}
                disabled={!canCreate || isCreating}
              >
                Add item
              </button>
            </div>

            {items.map((item, index) => (
              <div className="procurement-item-row" key={item.id}>
                <label className="procurement-field">
                  <span>Item {index + 1}</span>
                  <input
                    value={item.description}
                    onChange={(event) => updateItem(item.id, { description: event.target.value })}
                    placeholder="Item description"
                    disabled={!canCreate || isCreating}
                  />
                </label>
                <label className="procurement-field">
                  <span>Qty</span>
                  <input
                    min="0.01"
                    step="0.01"
                    type="number"
                    value={item.quantity}
                    onChange={(event) => updateItem(item.id, { quantity: Number(event.target.value) })}
                    disabled={!canCreate || isCreating}
                  />
                </label>
                <label className="procurement-field">
                  <span>Unit price</span>
                  <input
                    min="0"
                    step="0.01"
                    type="number"
                    value={item.unitPrice}
                    onChange={(event) => updateItem(item.id, { unitPrice: Number(event.target.value) })}
                    disabled={!canCreate || isCreating}
                  />
                </label>
                <label className="procurement-field">
                  <span>Currency</span>
                  <input
                    maxLength={3}
                    value={item.currency}
                    onChange={(event) => updateItem(item.id, { currency: event.target.value.toUpperCase() })}
                    disabled={!canCreate || isCreating}
                  />
                </label>
                <button
                  className="procurement-icon-button"
                  type="button"
                  onClick={() => removeItem(item.id)}
                  disabled={!canCreate || isCreating || items.length === 1}
                  aria-label={`Remove item ${index + 1}`}
                >
                  x
                </button>
              </div>
            ))}
          </div>

          <button className="procurement-primary-button" type="submit" disabled={!canCreate || isCreating}>
            {isCreating ? "Creating..." : "Create Draft"}
          </button>
        </form>

        <div className="procurement-panel">
          <div className="procurement-panel-heading">
            <div>
              <h2>Requests list</h2>
              <p>{isLoading ? "Loading requests..." : `${sortedRequests.length} request records`}</p>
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

          {!isLoading && sortedRequests.length === 0 ? (
            <p>No purchase requests have been created yet.</p>
          ) : null}

          {sortedRequests.length > 0 ? (
            <div className="procurement-list">
              {sortedRequests.map((request) => (
                <article className="procurement-request-card" key={request.id}>
                  <div className="procurement-request-card-main">
                    <div>
                      <strong>{request.requestNumber} - {request.title}</strong>
                      <span>{request.description || "No description provided."}</span>
                    </div>
                    <StatusPill status={request.status} />
                  </div>
                  <div className="procurement-request-meta">
                    <span>{request.items.length} items</span>
                    <span>{formatCurrency(getRequestTotal(request))}</span>
                    <span>Updated {formatDate(request.updatedAt)}</span>
                  </div>
                  {request.status === "draft" && canCreate ? (
                    <button
                      className="procurement-primary-button"
                      type="button"
                      onClick={() => void handleSubmitDraft(request)}
                      disabled={submittingId === request.id}
                    >
                      {submittingId === request.id ? "Submitting..." : "Submit Draft"}
                    </button>
                  ) : null}
                </article>
              ))}
            </div>
          ) : null}
        </div>
      </div>
    </section>
  );
}

function StatusPill({ status }: { status: PurchaseRequest["status"] }) {
  return <span className={`procurement-status procurement-status-${status}`}>{status}</span>;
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
