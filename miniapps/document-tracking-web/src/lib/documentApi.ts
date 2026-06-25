const defaultDocumentTrackingApiBaseUrl = "http://localhost:54321";

export const documentTrackingApiBaseUrl =
  import.meta.env.VITE_DOCUMENT_TRACKING_API_BASE_URL?.replace(/\/$/, "") ??
  defaultDocumentTrackingApiBaseUrl;

export type DocumentStatus =
  | "received"
  | "in_review"
  | "approved"
  | "rejected"
  | "archived";

export type DocumentRecord = {
  id: string;
  documentNumber: string;
  title: string;
  description: string | null;
  documentType: string;
  status: DocumentStatus;
  ownerUserId: string;
  businessUnitId: string;
  receivedAt: string;
  dueAt: string | null;
  closedAt: string | null;
  createdAt: string;
  updatedAt: string;
};

export type CreateDocumentRequest = {
  title: string;
  description?: string;
  documentType: string;
  receivedAt?: string;
  dueAt?: string;
};

export type UpdateDocumentRequest = {
  title?: string;
  description?: string;
  documentType?: string;
  status?: DocumentStatus;
  dueAt?: string;
};

export type DocumentTokenProvider = () => Promise<string>;

export type ChartSegment = {
  key: string;
  label: string;
  count: number;
};

export type DocumentStatusWidgetData = {
  total: number;
  segments: ChartSegment[];
};

export type ChartPoint = {
  label: string;
  value: number;
};

export type DocumentAgingWidgetData = {
  points: ChartPoint[];
};

export async function listDocuments(
  apiBaseUrl: string,
  getAppToken: DocumentTokenProvider,
  signal?: AbortSignal
): Promise<DocumentRecord[]> {
  return authenticatedRequest<DocumentRecord[]>(apiBaseUrl, getAppToken, "/documents", { signal });
}

export async function createDocument(
  apiBaseUrl: string,
  getAppToken: DocumentTokenProvider,
  request: CreateDocumentRequest
): Promise<DocumentRecord> {
  return authenticatedRequest<DocumentRecord>(apiBaseUrl, getAppToken, "/documents", {
    method: "POST",
    body: JSON.stringify(request)
  });
}

export async function updateDocument(
  apiBaseUrl: string,
  getAppToken: DocumentTokenProvider,
  documentId: string,
  request: UpdateDocumentRequest
): Promise<DocumentRecord> {
  return authenticatedRequest<DocumentRecord>(apiBaseUrl, getAppToken, `/documents/${documentId}`, {
    method: "PATCH",
    body: JSON.stringify(request)
  });
}

export async function getDocumentStatusWidgetData(
  apiBaseUrl: string,
  getAppToken: DocumentTokenProvider,
  signal?: AbortSignal
): Promise<DocumentStatusWidgetData> {
  return authenticatedRequest<DocumentStatusWidgetData>(
    apiBaseUrl,
    getAppToken,
    "/widgets/document-status/data",
    { signal }
  );
}

export async function getDocumentAgingWidgetData(
  apiBaseUrl: string,
  getAppToken: DocumentTokenProvider,
  signal?: AbortSignal
): Promise<DocumentAgingWidgetData> {
  return authenticatedRequest<DocumentAgingWidgetData>(
    apiBaseUrl,
    getAppToken,
    "/widgets/document-aging/data",
    { signal }
  );
}

async function authenticatedRequest<TResponse>(
  apiBaseUrl: string,
  getAppToken: DocumentTokenProvider,
  path: string,
  init: RequestInit = {}
): Promise<TResponse> {
  const token = await getAppToken();
  const headers = new Headers(init.headers);
  headers.set("Authorization", `Bearer ${token}`);

  if (init.body && !headers.has("Content-Type")) {
    headers.set("Content-Type", "application/json");
  }

  const response = await fetch(`${apiBaseUrl.replace(/\/$/, "")}${path}`, {
    ...init,
    headers
  });

  return parseJsonResponse<TResponse>(response, "Document Tracking API request failed");
}

async function parseJsonResponse<TResponse>(
  response: Response,
  fallbackMessage: string
): Promise<TResponse> {
  if (response.ok) {
    return response.json() as Promise<TResponse>;
  }

  let detail = `${fallbackMessage} with status ${response.status}`;
  try {
    const problem = (await response.json()) as {
      title?: string;
      detail?: string;
      errors?: Record<string, string[]>;
    };
    const validationErrors = problem.errors
      ? Object.values(problem.errors)
          .flat()
          .filter(Boolean)
          .join(" ")
      : "";
    detail = validationErrors || problem.detail || problem.title || detail;
  } catch {
    // Keep the status-based fallback when the response body is not JSON.
  }

  throw new Error(detail);
}
