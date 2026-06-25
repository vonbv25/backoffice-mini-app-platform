export type PlatformUserContext = {
  userId: string;
  email: string;
  displayName: string;
  roles: string[];
  teams: PlatformTeamContext[];
};

export type PlatformTeamContext = {
  id: string;
  name: string;
  businessUnitId: string;
};

export type PlatformBusinessUnitContext = {
  id: string;
  code: string;
  name: string;
};

export type PlatformAppMetadata = {
  id: string;
  appKey: string;
  name: string;
  version: string;
  remoteEntryUrl: string;
  moduleScope: string;
  exposedModule: string;
  apiBaseUrl: string;
  runningInsidePlatform: boolean;
};

export type PlatformWidgetMetadata = {
  id: string;
  widgetId: string;
  widgetKey: string;
  name: string;
  description: string;
  remoteEntryUrl: string;
  moduleScope: string;
  exposedModule: string;
  requiredPermission: string;
  configSchema: string;
};

export type PlatformNotificationHelper = {
  success(message: string, options?: { title?: string }): void;
  error(message: string, options?: { title?: string }): void;
};

export type RecordOpenRequest = {
  appKey: string;
  recordType: string;
  recordId: string;
  route?: string;
};

export type PlatformNavigationHelper = {
  navigateTo(route: string): void;
  openRecord(request: RecordOpenRequest): void;
};

export type PlatformAppTokenProvider = {
  getAppToken(): Promise<string>;
};

export type RemoteModuleReadyEvent = {
  type: "REMOTE_MODULE_READY";
  payload: {
    appKey: string;
    moduleScope: string;
    timestamp: string;
  };
};

export type RemoteModuleErrorEvent = {
  type: "REMOTE_MODULE_ERROR";
  payload: {
    appKey: string;
    moduleScope: string;
    message: string;
    code?: string;
  };
};

export type ShellNotifySuccessEvent = {
  type: "SHELL_NOTIFY_SUCCESS";
  payload: {
    message: string;
    title?: string;
    appKey?: string;
  };
};

export type ShellNotifyErrorEvent = {
  type: "SHELL_NOTIFY_ERROR";
  payload: {
    message: string;
    title?: string;
    appKey?: string;
  };
};

export type RecordOpenRequestedEvent = {
  type: "RECORD_OPEN_REQUESTED";
  payload: RecordOpenRequest;
};

export type PlatformRuntimeEvent =
  | RemoteModuleReadyEvent
  | RemoteModuleErrorEvent
  | ShellNotifySuccessEvent
  | ShellNotifyErrorEvent
  | RecordOpenRequestedEvent;

export type PlatformRuntimeEventName = PlatformRuntimeEvent["type"];

export type PlatformRuntimeEventForName<TName extends PlatformRuntimeEventName> = Extract<
  PlatformRuntimeEvent,
  { type: TName }
>;

export type PlatformEventHandler<TName extends PlatformRuntimeEventName> = (
  event: PlatformRuntimeEventForName<TName>
) => void;

export type PlatformEventBus = {
  emit(event: PlatformRuntimeEvent): boolean;
  subscribe<TName extends PlatformRuntimeEventName>(
    eventName: TName,
    handler: PlatformEventHandler<TName>
  ): () => void;
};

export type PlatformRuntimeContext = {
  currentUser: PlatformUserContext;
  businessUnit: PlatformBusinessUnitContext | null;
  app: PlatformAppMetadata;
  permissions: string[];
  getAppToken: PlatformAppTokenProvider["getAppToken"];
  notifications: PlatformNotificationHelper;
  navigation: PlatformNavigationHelper;
  eventBus: PlatformEventBus;
};

export type WidgetRuntimeContext = {
  workspaceId: string;
  workspaceWidgetId: string;
  config: Record<string, unknown>;
  currentUser: PlatformUserContext;
  businessUnit: PlatformBusinessUnitContext | null;
  app: PlatformAppMetadata;
  widget: PlatformWidgetMetadata;
  permissions: string[];
  getAppToken: PlatformAppTokenProvider["getAppToken"];
  notifications: PlatformNotificationHelper;
  navigation: PlatformNavigationHelper;
  eventBus: PlatformEventBus;
};

export type RuntimeEventValidationResult =
  | { success: true; event: PlatformRuntimeEvent }
  | { success: false; error: string };

const platformRuntimeEventNames = new Set<string>([
  "REMOTE_MODULE_READY",
  "REMOTE_MODULE_ERROR",
  "SHELL_NOTIFY_SUCCESS",
  "SHELL_NOTIFY_ERROR",
  "RECORD_OPEN_REQUESTED"
]);

type Listener = (event: PlatformRuntimeEvent) => void;

type PlatformEventBusOptions = {
  onEvent?: (event: PlatformRuntimeEvent) => void;
  onInvalidEvent?: (event: unknown, error: string) => void;
};

export function createPlatformEventBus(options: PlatformEventBusOptions = {}): PlatformEventBus {
  const listeners = new Map<PlatformRuntimeEventName, Set<Listener>>();

  return {
    emit(event) {
      const validation = parsePlatformRuntimeEvent(event);

      if (!validation.success) {
        options.onInvalidEvent?.(event, validation.error);
        return false;
      }

      options.onEvent?.(validation.event);
      listeners.get(validation.event.type)?.forEach((listener) => listener(validation.event));
      return true;
    },
    subscribe<TName extends PlatformRuntimeEventName>(
      eventName: TName,
      handler: PlatformEventHandler<TName>
    ) {
      const eventListeners = listeners.get(eventName) ?? new Set<Listener>();
      const listener = handler as Listener;

      eventListeners.add(listener);
      listeners.set(eventName, eventListeners);

      return () => {
        eventListeners.delete(listener);
      };
    }
  };
}

export function parsePlatformRuntimeEvent(event: unknown): RuntimeEventValidationResult {
  if (!isObject(event)) {
    return invalid("Runtime event must be an object.");
  }

  const type = event.type;
  if (typeof type !== "string" || !platformRuntimeEventNames.has(type)) {
    return invalid("Runtime event type is not supported.");
  }

  if (!isObject(event.payload)) {
    return invalid(`${type} payload must be an object.`);
  }

  switch (type) {
    case "REMOTE_MODULE_READY":
      return validateRemoteModuleReadyEvent(event.payload);
    case "REMOTE_MODULE_ERROR":
      return validateRemoteModuleErrorEvent(event.payload);
    case "SHELL_NOTIFY_SUCCESS":
      return validateShellNotifyEvent(type, event.payload);
    case "SHELL_NOTIFY_ERROR":
      return validateShellNotifyEvent(type, event.payload);
    case "RECORD_OPEN_REQUESTED":
      return validateRecordOpenRequestedEvent(event.payload);
    default:
      return invalid("Runtime event type is not supported.");
  }
}

function validateRemoteModuleReadyEvent(payload: Record<string, unknown>): RuntimeEventValidationResult {
  const missingField = getMissingStringField(payload, ["appKey", "moduleScope", "timestamp"]);
  if (missingField) {
    return invalid(`REMOTE_MODULE_READY payload requires ${missingField}.`);
  }

  if (Number.isNaN(Date.parse(payload.timestamp as string))) {
    return invalid("REMOTE_MODULE_READY timestamp must be an ISO-compatible date string.");
  }

  return {
    success: true,
    event: {
      type: "REMOTE_MODULE_READY",
      payload: {
        appKey: payload.appKey as string,
        moduleScope: payload.moduleScope as string,
        timestamp: payload.timestamp as string
      }
    }
  };
}

function validateRemoteModuleErrorEvent(payload: Record<string, unknown>): RuntimeEventValidationResult {
  const missingField = getMissingStringField(payload, ["appKey", "moduleScope", "message"]);
  if (missingField) {
    return invalid(`REMOTE_MODULE_ERROR payload requires ${missingField}.`);
  }

  if (!isOptionalString(payload.code)) {
    return invalid("REMOTE_MODULE_ERROR code must be a string when provided.");
  }

  return {
    success: true,
    event: {
      type: "REMOTE_MODULE_ERROR",
      payload: {
        appKey: payload.appKey as string,
        moduleScope: payload.moduleScope as string,
        message: payload.message as string,
        code: payload.code as string | undefined
      }
    }
  };
}

function validateShellNotifyEvent(
  type: "SHELL_NOTIFY_SUCCESS" | "SHELL_NOTIFY_ERROR",
  payload: Record<string, unknown>
): RuntimeEventValidationResult {
  const missingField = getMissingStringField(payload, ["message"]);
  if (missingField) {
    return invalid(`${type} payload requires ${missingField}.`);
  }

  if (!isOptionalString(payload.title) || !isOptionalString(payload.appKey)) {
    return invalid(`${type} title and appKey must be strings when provided.`);
  }

  return {
    success: true,
    event: {
      type,
      payload: {
        message: payload.message as string,
        title: payload.title as string | undefined,
        appKey: payload.appKey as string | undefined
      }
    }
  };
}

function validateRecordOpenRequestedEvent(
  payload: Record<string, unknown>
): RuntimeEventValidationResult {
  const missingField = getMissingStringField(payload, ["appKey", "recordType", "recordId"]);
  if (missingField) {
    return invalid(`RECORD_OPEN_REQUESTED payload requires ${missingField}.`);
  }

  if (!isOptionalString(payload.route)) {
    return invalid("RECORD_OPEN_REQUESTED route must be a string when provided.");
  }

  return {
    success: true,
    event: {
      type: "RECORD_OPEN_REQUESTED",
      payload: {
        appKey: payload.appKey as string,
        recordType: payload.recordType as string,
        recordId: payload.recordId as string,
        route: payload.route as string | undefined
      }
    }
  };
}

function getMissingStringField(payload: Record<string, unknown>, fields: string[]) {
  return fields.find((field) => !isNonEmptyString(payload[field]));
}

function isObject(value: unknown): value is Record<string, unknown> {
  return typeof value === "object" && value !== null && !Array.isArray(value);
}

function isNonEmptyString(value: unknown): value is string {
  return typeof value === "string" && value.trim().length > 0;
}

function isOptionalString(value: unknown): value is string | undefined {
  return typeof value === "undefined" || typeof value === "string";
}

function invalid(error: string): RuntimeEventValidationResult {
  return { success: false, error };
}
