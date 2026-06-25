const defaultProcurementApiBaseUrl = "http://localhost:54319";

export const procurementApiBaseUrl =
  import.meta.env.VITE_PROCUREMENT_API_BASE_URL?.replace(/\/$/, "") ??
  defaultProcurementApiBaseUrl;

export type ProcurementHealthResponse = {
  status: string;
  service: string;
  environment: string;
};

export type PurchaseRequestStatus = "draft" | "submitted" | "approved" | "rejected";

export type PurchaseRequestItem = {
  id: string;
  description: string;
  quantity: number;
  unitPrice: number;
  currency: string;
};

export type ProcurementApproval = {
  id: string;
  approverUserId: string;
  decision: "approved" | "rejected";
  comments: string | null;
  decidedAt: string | null;
};

export type PurchaseRequest = {
  id: string;
  requestNumber: string;
  businessUnitId: string;
  requesterUserId: string;
  title: string;
  description: string | null;
  status: PurchaseRequestStatus;
  submittedAt: string | null;
  createdAt: string;
  updatedAt: string;
  items: PurchaseRequestItem[];
  approvals: ProcurementApproval[];
};

export type CreatePurchaseRequestItem = {
  description: string;
  quantity: number;
  unitPrice: number;
  currency: string;
};

export type CreatePurchaseRequestRequest = {
  title: string;
  description?: string;
  items: CreatePurchaseRequestItem[];
};

export type ProcurementTokenProvider = () => Promise<string>;

export type PendingApprovalWidgetItem = {
  id: string;
  requestNumber: string;
  title: string;
  requesterUserId: string;
  submittedAt: string | null;
  updatedAt: string;
};

export type PendingApprovalsWidgetData = {
  items: PendingApprovalWidgetItem[];
  count: number;
};

export type MyPurchaseRequestWidgetItem = {
  id: string;
  requestNumber: string;
  title: string;
  status: PurchaseRequestStatus;
  submittedAt: string | null;
  updatedAt: string;
};

export type MyPurchaseRequestsWidgetData = {
  items: MyPurchaseRequestWidgetItem[];
  count: number;
};

export type ChartSegment = {
  key: PurchaseRequestStatus;
  label: string;
  count: number;
};

export type ProcurementRequestStatusWidgetData = {
  total: number;
  segments: ChartSegment[];
};

export type ChartPoint = {
  label: string;
  value: number;
};

export type ProcurementSpendTrendWidgetData = {
  points: ChartPoint[];
};

export async function getProcurementHealth(
  apiBaseUrl = procurementApiBaseUrl,
  signal?: AbortSignal
): Promise<ProcurementHealthResponse> {
  const response = await fetch(`${apiBaseUrl.replace(/\/$/, "")}/health`, { signal });

  if (!response.ok) {
    throw new Error(`Procurement health request failed with status ${response.status}`);
  }

  return response.json() as Promise<ProcurementHealthResponse>;
}

export async function listPurchaseRequests(
  apiBaseUrl: string,
  getAppToken: ProcurementTokenProvider,
  signal?: AbortSignal
): Promise<PurchaseRequest[]> {
  return authenticatedRequest<PurchaseRequest[]>(apiBaseUrl, getAppToken, "/purchase-requests", {
    signal
  });
}

export async function createPurchaseRequest(
  apiBaseUrl: string,
  getAppToken: ProcurementTokenProvider,
  request: CreatePurchaseRequestRequest
): Promise<PurchaseRequest> {
  return authenticatedRequest<PurchaseRequest>(apiBaseUrl, getAppToken, "/purchase-requests", {
    method: "POST",
    body: JSON.stringify(request)
  });
}

export async function submitPurchaseRequest(
  apiBaseUrl: string,
  getAppToken: ProcurementTokenProvider,
  purchaseRequestId: string
): Promise<PurchaseRequest> {
  return authenticatedRequest<PurchaseRequest>(
    apiBaseUrl,
    getAppToken,
    `/purchase-requests/${purchaseRequestId}/submit`,
    { method: "POST" }
  );
}

export async function approvePurchaseRequest(
  apiBaseUrl: string,
  getAppToken: ProcurementTokenProvider,
  purchaseRequestId: string,
  comments?: string
): Promise<PurchaseRequest> {
  return decidePurchaseRequest(apiBaseUrl, getAppToken, purchaseRequestId, "approve", comments);
}

export async function rejectPurchaseRequest(
  apiBaseUrl: string,
  getAppToken: ProcurementTokenProvider,
  purchaseRequestId: string,
  comments?: string
): Promise<PurchaseRequest> {
  return decidePurchaseRequest(apiBaseUrl, getAppToken, purchaseRequestId, "reject", comments);
}

export async function getPendingApprovalsWidgetData(
  apiBaseUrl: string,
  getAppToken: ProcurementTokenProvider,
  signal?: AbortSignal
): Promise<PendingApprovalsWidgetData> {
  return authenticatedRequest<PendingApprovalsWidgetData>(
    apiBaseUrl,
    getAppToken,
    "/widgets/pending-approvals/data",
    { signal }
  );
}

export async function getMyPurchaseRequestsWidgetData(
  apiBaseUrl: string,
  getAppToken: ProcurementTokenProvider,
  signal?: AbortSignal
): Promise<MyPurchaseRequestsWidgetData> {
  return authenticatedRequest<MyPurchaseRequestsWidgetData>(
    apiBaseUrl,
    getAppToken,
    "/widgets/my-purchase-requests/data",
    { signal }
  );
}

export async function getProcurementRequestStatusWidgetData(
  apiBaseUrl: string,
  getAppToken: ProcurementTokenProvider,
  signal?: AbortSignal
): Promise<ProcurementRequestStatusWidgetData> {
  return authenticatedRequest<ProcurementRequestStatusWidgetData>(
    apiBaseUrl,
    getAppToken,
    "/widgets/procurement-request-status/data",
    { signal }
  );
}

export async function getProcurementSpendTrendWidgetData(
  apiBaseUrl: string,
  getAppToken: ProcurementTokenProvider,
  signal?: AbortSignal
): Promise<ProcurementSpendTrendWidgetData> {
  return authenticatedRequest<ProcurementSpendTrendWidgetData>(
    apiBaseUrl,
    getAppToken,
    "/widgets/procurement-spend-trend/data",
    { signal }
  );
}

async function decidePurchaseRequest(
  apiBaseUrl: string,
  getAppToken: ProcurementTokenProvider,
  purchaseRequestId: string,
  decision: "approve" | "reject",
  comments?: string
): Promise<PurchaseRequest> {
  return authenticatedRequest<PurchaseRequest>(
    apiBaseUrl,
    getAppToken,
    `/purchase-requests/${purchaseRequestId}/${decision}`,
    {
      method: "POST",
      body: JSON.stringify({ comments: comments?.trim() || null })
    }
  );
}

async function authenticatedRequest<TResponse>(
  apiBaseUrl: string,
  getAppToken: ProcurementTokenProvider,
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

  return parseJsonResponse<TResponse>(response, "Procurement API request failed");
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
