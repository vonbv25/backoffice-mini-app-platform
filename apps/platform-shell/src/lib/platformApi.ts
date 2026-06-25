const defaultPlatformApiBaseUrl = "http://localhost:54317";
const defaultDevelopmentUserEmail = "admin@local.backoffice";

export const platformApiBaseUrl =
  import.meta.env.VITE_PLATFORM_API_BASE_URL?.replace(/\/$/, "") ?? defaultPlatformApiBaseUrl;

const developmentUserEmail =
  import.meta.env.VITE_DEV_USER_EMAIL?.trim() || defaultDevelopmentUserEmail;

const developmentAuthHeaders = {
  "X-Dev-User-Email": developmentUserEmail
};

export type PlatformHealthResponse = {
  status: string;
  service: string;
  environment: string;
};

export type BusinessUnitContext = {
  id: string;
  code: string;
  name: string;
};

export type CurrentUserContext = {
  userId: string;
  email: string;
  displayName: string;
  businessUnits: BusinessUnitContext[];
  teams: Array<{
    id: string;
    name: string;
    businessUnitId: string;
    businessUnitCode: string;
    businessUnitName: string;
  }>;
  roles: string[];
  permissions: string[];
};

export type AdminAppCatalogItem = {
  id: string;
  slug: string;
  name: string;
  description: string;
  publisher: string;
  category: string;
  version: string;
  manifestUrl: string;
  remoteEntryUrl: string;
  moduleScope: string;
  exposedModule: string;
  isEnabled: boolean;
  installation: {
    id: string;
    businessUnitId: string;
    status: string;
    visibilityScopes: AppVisibilityScope[];
  } | null;
};

export type TenantSummary = {
  id: string;
  code: string;
  name: string;
  canManage: boolean;
};

export type TenantAppAvailability = {
  appId: string;
  appKey: string;
  name: string;
  description: string;
  category: string;
  version: string;
  isCatalogEnabled: boolean;
  installationId: string | null;
  status: string;
  isInstalled: boolean;
  isEnabledForTenant: boolean;
};

export type TenantWidgetAvailability = {
  widgetId: string;
  widgetKey: string;
  name: string;
  description: string;
  appId: string;
  appKey: string;
  appName: string;
  isEnabledForTenant: boolean;
};

export type TenantBrandingSettings = {
  businessUnitId: string;
  businessUnitName: string;
  displayNameOverride: string | null;
  logoUrl: string | null;
  backgroundImageUrl: string | null;
  backgroundColor: string | null;
  primaryColor: string | null;
  accentColor: string | null;
  surfaceColor: string | null;
};

export type TenantBrandingSettingsRequest = {
  displayNameOverride?: string | null;
  logoUrl?: string | null;
  backgroundImageUrl?: string | null;
  backgroundColor?: string | null;
  primaryColor?: string | null;
  accentColor?: string | null;
  surfaceColor?: string | null;
};

export type TenantAnnouncement = {
  businessUnitId: string;
  title: string;
  message: string;
  tone: "info" | "success" | "warning" | "critical";
  isEnabled: boolean;
  startsAt: string | null;
  endsAt: string | null;
  isDismissible: boolean;
};

export type TenantAnnouncementRequest = {
  title: string;
  message: string;
  tone: "info" | "success" | "warning" | "critical";
  isEnabled: boolean;
  startsAt?: string | null;
  endsAt?: string | null;
  isDismissible: boolean;
};

export type TenantShellSettings = {
  branding: TenantBrandingSettings | null;
  announcement: TenantAnnouncement | null;
};

export type AppVisibilityScope = {
  scopeType: "BusinessUnit" | "Role" | "Team";
  scopeId: string;
  displayName: string;
};

export type AppVisibilityScopeRequest = {
  scopeType: "BusinessUnit" | "Role" | "Team";
  scopeId?: string;
  scopeName?: string;
};

export type AvailableApp = {
  id: string;
  appKey: string;
  name: string;
  description: string;
  iconUrl: string | null;
  launchRoute: string;
  category: string;
  installationStatus: string;
  version: string;
  remoteEntryUrl: string;
  moduleScope: string;
  exposedModule: string;
  businessUnitIds: string[];
  isAdded: boolean;
};

export type AppInstallationResponse = {
  id: string;
  appId: string;
  businessUnitId: string;
  appKey: string;
  appName: string;
  appVersion: string;
  status: string;
  wasCreated: boolean;
  installedAt: string;
  permissions: string[];
  visibilityScopes: AppVisibilityScope[];
};

export type AppVisibilityScopesResponse = {
  appInstallationId: string;
  appId: string;
  businessUnitId: string;
  visibilityScopes: AppVisibilityScope[];
};

export type UserAppPreferenceResponse = {
  appId: string;
  isAdded: boolean;
  status: string;
  isShortcut: boolean;
  shortcutSortOrder: number | null;
};

export type AppTokenIssueResponse = {
  accessToken: string;
  tokenType: string;
  expiresAt: string;
  expiresInSeconds: number;
  appId: string;
  appKey: string;
  businessUnitId: string;
  teamIds: string[];
  permissions: string[];
};

export type WidgetLibraryItem = {
  id: string;
  widgetKey: string;
  name: string;
  description: string;
  appId: string;
  appKey: string;
  appName: string;
  appVersion: string;
  remoteEntryUrl: string;
  moduleScope: string;
  exposedModule: string;
  defaultWidth: number;
  defaultHeight: number;
  requiredPermission: string;
  configSchema: string;
  requiredAppKeys: string[];
  allowedOrigins: string[];
  permissions: string[];
};

export type WorkspaceWidget = {
  id: string;
  widgetId: string;
  widgetKey: string;
  name: string;
  description: string;
  appId: string;
  appKey: string;
  appName: string;
  appVersion: string;
  remoteEntryUrl: string;
  moduleScope: string;
  exposedModule: string;
  allowedOrigins: string[];
  requiredAppKeys: string[];
  permissions: string[];
  requiredPermission: string;
  configSchema: string;
  x: number;
  y: number;
  width: number;
  height: number;
  config: Record<string, unknown>;
};

export type WorkspaceShare = {
  id: string;
  targetType: "BusinessUnit" | "Team";
  targetId: string;
  accessLevel: "view" | "edit";
  targetName: string;
};

export type Workspace = {
  id: string;
  name: string;
  ownerUserId: string;
  businessUnitId: string;
  createdAt: string;
  updatedAt: string;
  isOwner: boolean;
  isHome: boolean;
  currentUserAccessLevel: "view" | "edit";
  widgets: WorkspaceWidget[];
  shares: WorkspaceShare[];
};

export type CreateWorkspaceRequest = {
  name: string;
  businessUnitId?: string;
};

export type UpdateWorkspaceRequest = {
  name: string;
};

export type ShareWorkspaceRequest = {
  targetType: "BusinessUnit" | "Team";
  targetId: string;
  accessLevel: "view" | "edit";
};

export type AddWorkspaceWidgetRequest = {
  widgetId: string;
  x: number;
  y: number;
  width: number;
  height: number;
  config?: Record<string, unknown>;
};

export type UpdateWorkspaceWidgetRequest = {
  x?: number;
  y?: number;
  width?: number;
  height?: number;
  config?: Record<string, unknown>;
};

export type PlatformInsightsData = {
  myAppsCount: number;
  workspaceCount: number;
  sharedWorkspaceCount: number;
  availableWidgetCount: number;
  currentWorkspaceWidgetCount: number;
  generatedAt: string;
};

export type OperationsMetric = {
  key: string;
  label: string;
  value: number;
  tone: "info" | "success" | "warning" | "critical" | string;
};

export type OperationsTask = {
  id: string;
  title: string;
  status: string;
  workflowName: string;
  subjectType: string;
  subjectId: string;
  dueAt: string | null;
};

export type OperationsModuleHealth = {
  moduleKey: string;
  name: string;
  category: string;
  status: string;
  openWorkItems: number;
};

export type OrganizationUnit = {
  id: string;
  code: string;
  name: string;
  type: string;
  parentOrganizationUnitId: string | null;
};

export type OperationsOverview = {
  businessUnitId: string;
  businessUnitName: string;
  metrics: OperationsMetric[];
  tasks: OperationsTask[];
  moduleHealth: OperationsModuleHealth[];
  organizationUnits: OrganizationUnit[];
  generatedAt: string;
};

export type WorkflowDefinitionSummary = {
  id: string;
  businessUnitId: string;
  workflowKey: string;
  name: string;
  description: string;
  moduleKey: string | null;
  isEnabled: boolean;
  activeInstances: number;
  openTasks: number;
  updatedAt: string;
};

export async function getPlatformHealth(signal?: AbortSignal): Promise<PlatformHealthResponse> {
  const response = await fetch(`${platformApiBaseUrl}/health`, { signal });

  if (!response.ok) {
    throw new Error(`Platform health request failed with status ${response.status}`);
  }

  return response.json() as Promise<PlatformHealthResponse>;
}

export async function getCurrentUser(signal?: AbortSignal): Promise<CurrentUserContext> {
  const response = await fetch(`${platformApiBaseUrl}/me`, {
    headers: developmentAuthHeaders,
    signal
  });

  return parseJsonResponse<CurrentUserContext>(response, "Current user request failed");
}

export async function getAdminApps(
  businessUnitId: string,
  signal?: AbortSignal
): Promise<AdminAppCatalogItem[]> {
  const url = new URL(`${platformApiBaseUrl}/admin/apps`);
  url.searchParams.set("businessUnitId", businessUnitId);

  const response = await fetch(url, {
    headers: developmentAuthHeaders,
    signal
  });

  return parseJsonResponse<AdminAppCatalogItem[]>(response, "Admin app catalog request failed");
}

export async function getAdminTenants(signal?: AbortSignal): Promise<TenantSummary[]> {
  const response = await fetch(`${platformApiBaseUrl}/admin/tenants`, {
    headers: developmentAuthHeaders,
    signal
  });

  return parseJsonResponse<TenantSummary[]>(response, "Tenant list request failed");
}

export async function getTenantApps(
  businessUnitId: string,
  signal?: AbortSignal
): Promise<TenantAppAvailability[]> {
  const response = await fetch(`${platformApiBaseUrl}/admin/tenants/${businessUnitId}/apps`, {
    headers: developmentAuthHeaders,
    signal
  });

  return parseJsonResponse<TenantAppAvailability[]>(response, "Tenant app request failed");
}

export async function updateTenantAppAvailability(
  businessUnitId: string,
  appId: string,
  isEnabled: boolean
): Promise<TenantAppAvailability> {
  const response = await fetch(
    `${platformApiBaseUrl}/admin/tenants/${businessUnitId}/apps/${appId}/availability`,
    {
      method: "PUT",
      headers: {
        ...developmentAuthHeaders,
        "Content-Type": "application/json"
      },
      body: JSON.stringify({ isEnabled })
    }
  );

  return parseJsonResponse<TenantAppAvailability>(response, "Tenant app availability update failed");
}

export async function getTenantWidgets(
  businessUnitId: string,
  signal?: AbortSignal
): Promise<TenantWidgetAvailability[]> {
  const response = await fetch(`${platformApiBaseUrl}/admin/tenants/${businessUnitId}/widgets`, {
    headers: developmentAuthHeaders,
    signal
  });

  return parseJsonResponse<TenantWidgetAvailability[]>(response, "Tenant widget request failed");
}

export async function updateTenantWidgetAvailability(
  businessUnitId: string,
  widgetId: string,
  isEnabled: boolean
): Promise<TenantWidgetAvailability> {
  const response = await fetch(
    `${platformApiBaseUrl}/admin/tenants/${businessUnitId}/widgets/${widgetId}/availability`,
    {
      method: "PUT",
      headers: {
        ...developmentAuthHeaders,
        "Content-Type": "application/json"
      },
      body: JSON.stringify({ isEnabled })
    }
  );

  return parseJsonResponse<TenantWidgetAvailability>(
    response,
    "Tenant widget availability update failed"
  );
}

export async function getTenantBranding(
  businessUnitId: string,
  signal?: AbortSignal
): Promise<TenantBrandingSettings> {
  const response = await fetch(`${platformApiBaseUrl}/admin/tenants/${businessUnitId}/branding`, {
    headers: developmentAuthHeaders,
    signal
  });

  return parseJsonResponse<TenantBrandingSettings>(response, "Tenant branding request failed");
}

export async function updateTenantBranding(
  businessUnitId: string,
  request: TenantBrandingSettingsRequest
): Promise<TenantBrandingSettings> {
  const response = await fetch(`${platformApiBaseUrl}/admin/tenants/${businessUnitId}/branding`, {
    method: "PUT",
    headers: {
      ...developmentAuthHeaders,
      "Content-Type": "application/json"
    },
    body: JSON.stringify(request)
  });

  return parseJsonResponse<TenantBrandingSettings>(response, "Tenant branding update failed");
}

export async function getTenantAnnouncement(
  businessUnitId: string,
  signal?: AbortSignal
): Promise<TenantAnnouncement> {
  const response = await fetch(`${platformApiBaseUrl}/admin/tenants/${businessUnitId}/announcement`, {
    headers: developmentAuthHeaders,
    signal
  });

  return parseJsonResponse<TenantAnnouncement>(response, "Tenant announcement request failed");
}

export async function getTenantWorkflows(
  businessUnitId: string,
  signal?: AbortSignal
): Promise<WorkflowDefinitionSummary[]> {
  const response = await fetch(`${platformApiBaseUrl}/admin/tenants/${businessUnitId}/workflows`, {
    headers: developmentAuthHeaders,
    signal
  });

  return parseJsonResponse<WorkflowDefinitionSummary[]>(response, "Tenant workflows request failed");
}

export async function updateTenantAnnouncement(
  businessUnitId: string,
  request: TenantAnnouncementRequest
): Promise<TenantAnnouncement> {
  const response = await fetch(`${platformApiBaseUrl}/admin/tenants/${businessUnitId}/announcement`, {
    method: "PUT",
    headers: {
      ...developmentAuthHeaders,
      "Content-Type": "application/json"
    },
    body: JSON.stringify(request)
  });

  return parseJsonResponse<TenantAnnouncement>(response, "Tenant announcement update failed");
}

export async function getTenantShellSettings(signal?: AbortSignal): Promise<TenantShellSettings> {
  const response = await fetch(`${platformApiBaseUrl}/tenant-shell-settings`, {
    headers: developmentAuthHeaders,
    signal
  });

  return parseJsonResponse<TenantShellSettings>(response, "Tenant shell settings request failed");
}

export async function getAvailableApps(signal?: AbortSignal): Promise<AvailableApp[]> {
  const response = await fetch(`${platformApiBaseUrl}/apps/available`, {
    headers: developmentAuthHeaders,
    signal
  });

  return parseJsonResponse<AvailableApp[]>(response, "Available apps request failed");
}

export async function getAppLibrary(signal?: AbortSignal): Promise<AvailableApp[]> {
  const response = await fetch(`${platformApiBaseUrl}/apps/library`, {
    headers: developmentAuthHeaders,
    signal
  });

  return parseJsonResponse<AvailableApp[]>(response, "App library request failed");
}

export async function getAppShortcuts(signal?: AbortSignal): Promise<AvailableApp[]> {
  const response = await fetch(`${platformApiBaseUrl}/apps/shortcuts`, {
    headers: developmentAuthHeaders,
    signal
  });

  return parseJsonResponse<AvailableApp[]>(response, "App shortcuts request failed");
}

export async function getWidgetLibrary(signal?: AbortSignal): Promise<WidgetLibraryItem[]> {
  const response = await fetch(`${platformApiBaseUrl}/widgets/library`, {
    headers: developmentAuthHeaders,
    signal
  });

  return parseJsonResponse<WidgetLibraryItem[]>(response, "Widget library request failed");
}

export async function listWorkspaces(signal?: AbortSignal): Promise<Workspace[]> {
  const response = await fetch(`${platformApiBaseUrl}/workspaces`, {
    headers: developmentAuthHeaders,
    signal
  });

  return parseJsonResponse<Workspace[]>(response, "Workspace list request failed");
}

export async function getHomeWorkspace(signal?: AbortSignal): Promise<Workspace | null> {
  const response = await fetch(`${platformApiBaseUrl}/workspaces/home`, {
    headers: developmentAuthHeaders,
    signal
  });

  return parseJsonResponse<Workspace | null>(response, "Home workspace request failed");
}

export async function createWorkspace(request: CreateWorkspaceRequest): Promise<Workspace> {
  const response = await fetch(`${platformApiBaseUrl}/workspaces`, {
    method: "POST",
    headers: {
      ...developmentAuthHeaders,
      "Content-Type": "application/json"
    },
    body: JSON.stringify(request)
  });

  return parseJsonResponse<Workspace>(response, "Workspace create request failed");
}

export async function getWorkspace(workspaceId: string, signal?: AbortSignal): Promise<Workspace> {
  const response = await fetch(`${platformApiBaseUrl}/workspaces/${workspaceId}`, {
    headers: developmentAuthHeaders,
    signal
  });

  return parseJsonResponse<Workspace>(response, "Workspace request failed");
}

export async function updateWorkspace(
  workspaceId: string,
  request: UpdateWorkspaceRequest
): Promise<Workspace> {
  const response = await fetch(`${platformApiBaseUrl}/workspaces/${workspaceId}`, {
    method: "PATCH",
    headers: {
      ...developmentAuthHeaders,
      "Content-Type": "application/json"
    },
    body: JSON.stringify(request)
  });

  return parseJsonResponse<Workspace>(response, "Workspace update request failed");
}

export async function deleteWorkspace(workspaceId: string): Promise<void> {
  const response = await fetch(`${platformApiBaseUrl}/workspaces/${workspaceId}`, {
    method: "DELETE",
    headers: developmentAuthHeaders
  });

  await parseEmptyResponse(response, "Workspace delete request failed");
}

export async function setHomeWorkspace(workspaceId: string): Promise<Workspace> {
  const response = await fetch(`${platformApiBaseUrl}/workspaces/${workspaceId}/home`, {
    method: "PUT",
    headers: developmentAuthHeaders
  });

  return parseJsonResponse<Workspace>(response, "Set home workspace request failed");
}

export async function shareWorkspace(
  workspaceId: string,
  request: ShareWorkspaceRequest
): Promise<Workspace> {
  const response = await fetch(`${platformApiBaseUrl}/workspaces/${workspaceId}/share`, {
    method: "POST",
    headers: {
      ...developmentAuthHeaders,
      "Content-Type": "application/json"
    },
    body: JSON.stringify(request)
  });

  return parseJsonResponse<Workspace>(response, "Workspace share request failed");
}

export async function deleteWorkspaceShare(
  workspaceId: string,
  shareId: string
): Promise<Workspace> {
  const response = await fetch(`${platformApiBaseUrl}/workspaces/${workspaceId}/share/${shareId}`, {
    method: "DELETE",
    headers: developmentAuthHeaders
  });

  return parseJsonResponse<Workspace>(response, "Workspace share removal request failed");
}

export async function addWorkspaceWidget(
  workspaceId: string,
  request: AddWorkspaceWidgetRequest
): Promise<WorkspaceWidget> {
  const response = await fetch(`${platformApiBaseUrl}/workspaces/${workspaceId}/widgets`, {
    method: "POST",
    headers: {
      ...developmentAuthHeaders,
      "Content-Type": "application/json"
    },
    body: JSON.stringify(request)
  });

  return parseJsonResponse<WorkspaceWidget>(response, "Add workspace widget request failed");
}

export async function updateWorkspaceWidget(
  workspaceId: string,
  workspaceWidgetId: string,
  request: UpdateWorkspaceWidgetRequest
): Promise<WorkspaceWidget> {
  const response = await fetch(
    `${platformApiBaseUrl}/workspaces/${workspaceId}/widgets/${workspaceWidgetId}`,
    {
      method: "PATCH",
      headers: {
        ...developmentAuthHeaders,
        "Content-Type": "application/json"
      },
      body: JSON.stringify(request)
    }
  );

  return parseJsonResponse<WorkspaceWidget>(response, "Workspace widget update request failed");
}

export async function deleteWorkspaceWidget(
  workspaceId: string,
  workspaceWidgetId: string
): Promise<void> {
  const response = await fetch(
    `${platformApiBaseUrl}/workspaces/${workspaceId}/widgets/${workspaceWidgetId}`,
    {
      method: "DELETE",
      headers: developmentAuthHeaders
    }
  );

  await parseEmptyResponse(response, "Workspace widget delete request failed");
}

export async function installAdminApp(
  appId: string,
  businessUnitId: string
): Promise<AppInstallationResponse> {
  const response = await fetch(`${platformApiBaseUrl}/admin/app-installations`, {
    method: "POST",
    headers: {
      ...developmentAuthHeaders,
      "Content-Type": "application/json"
    },
    body: JSON.stringify({ appId, businessUnitId })
  });

  return parseJsonResponse<AppInstallationResponse>(response, "App installation request failed");
}

export async function updateAdminAppVisibilityScopes(
  installationId: string,
  scopes: AppVisibilityScopeRequest[]
): Promise<AppVisibilityScopesResponse> {
  const response = await fetch(
    `${platformApiBaseUrl}/admin/app-installations/${installationId}/visibility-scopes`,
    {
      method: "PUT",
      headers: {
        ...developmentAuthHeaders,
        "Content-Type": "application/json"
      },
      body: JSON.stringify({ scopes })
    }
  );

  return parseJsonResponse<AppVisibilityScopesResponse>(response, "App visibility update failed");
}

export async function addMyApp(appId: string): Promise<UserAppPreferenceResponse> {
  const response = await fetch(`${platformApiBaseUrl}/apps/library/${appId}`, {
    method: "POST",
    headers: developmentAuthHeaders
  });

  return parseJsonResponse<UserAppPreferenceResponse>(response, "Add app request failed");
}

export async function removeMyApp(appId: string): Promise<UserAppPreferenceResponse> {
  const response = await fetch(`${platformApiBaseUrl}/apps/library/${appId}`, {
    method: "DELETE",
    headers: developmentAuthHeaders
  });

  return parseJsonResponse<UserAppPreferenceResponse>(response, "Remove app request failed");
}

export async function addAppShortcut(appId: string): Promise<UserAppPreferenceResponse> {
  const response = await fetch(`${platformApiBaseUrl}/apps/shortcuts/${appId}`, {
    method: "POST",
    headers: developmentAuthHeaders
  });

  return parseJsonResponse<UserAppPreferenceResponse>(response, "Add app shortcut request failed");
}

export async function removeAppShortcut(appId: string): Promise<UserAppPreferenceResponse> {
  const response = await fetch(`${platformApiBaseUrl}/apps/shortcuts/${appId}`, {
    method: "DELETE",
    headers: developmentAuthHeaders
  });

  return parseJsonResponse<UserAppPreferenceResponse>(response, "Remove app shortcut request failed");
}

export async function updateAppShortcutOrder(appIds: string[]): Promise<void> {
  const response = await fetch(`${platformApiBaseUrl}/apps/shortcuts/order`, {
    method: "PUT",
    headers: {
      ...developmentAuthHeaders,
      "Content-Type": "application/json"
    },
    body: JSON.stringify({ appIds })
  });

  await parseEmptyResponse(response, "Update app shortcut order request failed");
}

export async function issueAppToken(
  appId: string,
  signal?: AbortSignal
): Promise<AppTokenIssueResponse> {
  const response = await fetch(`${platformApiBaseUrl}/apps/${appId}/token`, {
    method: "POST",
    headers: developmentAuthHeaders,
    signal
  });

  return parseJsonResponse<AppTokenIssueResponse>(response, "App token request failed");
}

export async function getPlatformInsightsData(
  workspaceId?: string,
  signal?: AbortSignal
): Promise<PlatformInsightsData> {
  const url = new URL(`${platformApiBaseUrl}/widgets/platform/insights/data`);
  if (workspaceId) {
    url.searchParams.set("workspaceId", workspaceId);
  }

  const response = await fetch(url, {
    headers: developmentAuthHeaders,
    signal
  });

  return parseJsonResponse<PlatformInsightsData>(response, "Platform insights request failed");
}

export async function getOperationsOverview(signal?: AbortSignal): Promise<OperationsOverview> {
  const response = await fetch(`${platformApiBaseUrl}/operations/overview`, {
    headers: developmentAuthHeaders,
    signal
  });

  return parseJsonResponse<OperationsOverview>(response, "Operations overview request failed");
}

async function parseJsonResponse<T>(response: Response, fallbackMessage: string): Promise<T> {
  if (response.ok) {
    return response.json() as Promise<T>;
  }

  let detail = `${fallbackMessage} with status ${response.status}`;
  try {
    const problem = (await response.json()) as { title?: string; detail?: string };
    detail = problem.detail || problem.title || detail;
  } catch {
    // Keep the status-based fallback when the response body is not JSON.
  }

  throw new Error(detail);
}

async function parseEmptyResponse(response: Response, fallbackMessage: string): Promise<void> {
  if (response.ok) {
    return;
  }

  await parseJsonResponse<unknown>(response, fallbackMessage);
}
