import { useCallback, useEffect, useMemo, useState, type FormEvent } from "react";
import {
  createDocument,
  listDocuments,
  updateDocument,
  type DocumentRecord,
  type DocumentStatus
} from "../lib/documentApi";
import type { PlatformRuntimeContext } from "../runtime/platformRuntime";

type DocumentsPageProps = {
  platformContext: PlatformRuntimeContext;
  mode?: "all" | "review";
};

const statusOptions: { value: DocumentStatus; label: string }[] = [
  { value: "received", label: "Received" },
  { value: "in_review", label: "In review" },
  { value: "approved", label: "Approved" },
  { value: "rejected", label: "Rejected" },
  { value: "archived", label: "Archived" }
];

export function DocumentsPage({ platformContext, mode = "all" }: DocumentsPageProps) {
  const [documents, setDocuments] = useState<DocumentRecord[]>([]);
  const [errorMessage, setErrorMessage] = useState<string>();
  const [isLoading, setIsLoading] = useState(true);
  const [isSaving, setIsSaving] = useState(false);
  const [query, setQuery] = useState("");
  const [formState, setFormState] = useState({
    title: "",
    documentType: "Policy",
    description: "",
    dueAt: ""
  });

  const loadDocuments = useCallback(
    async (signal?: AbortSignal) => {
      setIsLoading(true);
      setErrorMessage(undefined);
      try {
        const response = await listDocuments(
          platformContext.app.apiBaseUrl,
          platformContext.getAppToken,
          signal
        );
        setDocuments(response);
      } catch (error) {
        if (!signal?.aborted) {
          setErrorMessage(error instanceof Error ? error.message : "Unable to load documents.");
        }
      } finally {
        if (!signal?.aborted) {
          setIsLoading(false);
        }
      }
    },
    [platformContext.app.apiBaseUrl, platformContext.getAppToken]
  );

  useEffect(() => {
    const controller = new AbortController();
    void loadDocuments(controller.signal);
    return () => controller.abort();
  }, [loadDocuments]);

  const filteredDocuments = useMemo(() => {
    const normalizedQuery = query.trim().toLowerCase();
    const baseDocuments = mode === "review"
      ? documents.filter((document) => document.status === "received" || document.status === "in_review")
      : documents;

    if (!normalizedQuery) {
      return baseDocuments;
    }

    return baseDocuments.filter((document) =>
      [document.documentNumber, document.title, document.documentType, document.status]
        .join(" ")
        .toLowerCase()
        .includes(normalizedQuery)
    );
  }, [documents, mode, query]);

  async function handleCreate(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setIsSaving(true);
    setErrorMessage(undefined);
    try {
      await createDocument(platformContext.app.apiBaseUrl, platformContext.getAppToken, {
        title: formState.title,
        documentType: formState.documentType,
        description: formState.description || undefined,
        dueAt: formState.dueAt ? new Date(formState.dueAt).toISOString() : undefined
      });
      setFormState({ title: "", documentType: "Policy", description: "", dueAt: "" });
      platformContext.notifications.success("Document created.", { title: "Document Tracking" });
      await loadDocuments();
    } catch (error) {
      const message = error instanceof Error ? error.message : "Unable to create document.";
      setErrorMessage(message);
      platformContext.notifications.error(message, { title: "Document Tracking" });
    } finally {
      setIsSaving(false);
    }
  }

  async function handleStatusChange(documentId: string, status: DocumentStatus) {
    setErrorMessage(undefined);
    try {
      const updated = await updateDocument(
        platformContext.app.apiBaseUrl,
        platformContext.getAppToken,
        documentId,
        { status }
      );
      setDocuments((current) => current.map((document) => document.id === updated.id ? updated : document));
      platformContext.notifications.success("Document status updated.", { title: "Document Tracking" });
    } catch (error) {
      const message = error instanceof Error ? error.message : "Unable to update document.";
      setErrorMessage(message);
      platformContext.notifications.error(message, { title: "Document Tracking" });
    }
  }

  return (
    <section className="document-page document-grid-form">
      <div className="document-panel document-form-panel">
        <div className="document-panel-heading">
          <div>
            <span className="document-section-kicker">Intake</span>
            <h2>Register document</h2>
          </div>
        </div>

        <form className="document-form" onSubmit={handleCreate}>
          <label className="document-field">
            Title
            <input
              required
              value={formState.title}
              onChange={(event) => setFormState((current) => ({ ...current, title: event.target.value }))}
              placeholder="Board approval memo"
            />
          </label>

          <label className="document-field">
            Type
            <select
              value={formState.documentType}
              onChange={(event) => setFormState((current) => ({ ...current, documentType: event.target.value }))}
            >
              <option>Policy</option>
              <option>Contract</option>
              <option>Invoice</option>
              <option>Memo</option>
              <option>Report</option>
            </select>
          </label>

          <label className="document-field">
            Due date
            <input
              type="date"
              value={formState.dueAt}
              onChange={(event) => setFormState((current) => ({ ...current, dueAt: event.target.value }))}
            />
          </label>

          <label className="document-field">
            Description
            <textarea
              value={formState.description}
              onChange={(event) => setFormState((current) => ({ ...current, description: event.target.value }))}
              placeholder="Notes for reviewers"
            />
          </label>

          <button className="document-primary-button" type="submit" disabled={isSaving}>
            {isSaving ? "Creating..." : "Create document"}
          </button>
        </form>
      </div>

      <div className="document-panel">
        <div className="document-panel-heading">
          <div>
            <span className="document-section-kicker">{mode === "review" ? "Review board" : "Registry"}</span>
            <h2>{mode === "review" ? "Open review queue" : "Document register"}</h2>
          </div>
          <label className="document-search">
            <span className="sr-only">Search documents</span>
            <input
              value={query}
              onChange={(event) => setQuery(event.target.value)}
              placeholder="Search documents"
            />
          </label>
        </div>

        {errorMessage ? <div className="document-notice document-notice-error">{errorMessage}</div> : null}
        {isLoading ? <div className="document-notice">Loading documents...</div> : null}

        <div className="document-list">
          {filteredDocuments.map((document) => (
            <article key={document.id} className="document-row-card">
              <div>
                <div className="document-row-title">
                  <strong>{document.title}</strong>
                  <span className={`document-status document-status-${document.status}`}>
                    {formatStatus(document.status)}
                  </span>
                </div>
                <p>{document.documentNumber} - {document.documentType}</p>
                <small>
                  Received {formatDate(document.receivedAt)}
                  {document.dueAt ? ` - Due ${formatDate(document.dueAt)}` : ""}
                </small>
              </div>
              <select
                value={document.status}
                onChange={(event) => handleStatusChange(document.id, event.target.value as DocumentStatus)}
                aria-label={`Status for ${document.title}`}
              >
                {statusOptions.map((option) => (
                  <option key={option.value} value={option.value}>{option.label}</option>
                ))}
              </select>
            </article>
          ))}

          {!isLoading && filteredDocuments.length === 0 ? (
            <div className="document-empty-state">No documents match this view.</div>
          ) : null}
        </div>
      </div>
    </section>
  );
}

function formatStatus(status: DocumentStatus) {
  return statusOptions.find((option) => option.value === status)?.label ?? status;
}

function formatDate(value: string) {
  return new Intl.DateTimeFormat(undefined, {
    month: "short",
    day: "numeric"
  }).format(new Date(value));
}
