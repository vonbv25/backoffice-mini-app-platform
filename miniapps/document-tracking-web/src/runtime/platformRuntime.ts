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

export type RecordOpenRequest = {
  appKey: string;
  recordType: string;
  recordId: string;
  route?: string;
};

export type PlatformRuntimeEvent =
  | {
      type: "REMOTE_MODULE_READY";
      payload: { appKey: string; moduleScope: string; timestamp: string };
    }
  | {
      type: "REMOTE_MODULE_ERROR";
      payload: { appKey: string; moduleScope: string; message: string; code?: string };
    }
  | {
      type: "SHELL_NOTIFY_SUCCESS";
      payload: { message: string; title?: string; appKey?: string };
    }
  | {
      type: "SHELL_NOTIFY_ERROR";
      payload: { message: string; title?: string; appKey?: string };
    }
  | {
      type: "RECORD_OPEN_REQUESTED";
      payload: RecordOpenRequest;
    };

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
  getAppToken(): Promise<string>;
  notifications: {
    success(message: string, options?: { title?: string }): void;
    error(message: string, options?: { title?: string }): void;
  };
  navigation: {
    navigateTo(route: string): void;
    openRecord(request: RecordOpenRequest): void;
  };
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
  getAppToken(): Promise<string>;
  notifications: PlatformRuntimeContext["notifications"];
  navigation: PlatformRuntimeContext["navigation"];
  eventBus: PlatformEventBus;
};

type Listener = (event: PlatformRuntimeEvent) => void;

export function createPlatformEventBus(options: {
  onEvent?: (event: PlatformRuntimeEvent) => void;
} = {}): PlatformEventBus {
  const listeners = new Map<PlatformRuntimeEventName, Set<Listener>>();

  return {
    emit(event) {
      options.onEvent?.(event);
      listeners.get(event.type)?.forEach((listener) => listener(event));
      return true;
    },
    subscribe<TName extends PlatformRuntimeEventName>(
      eventName: TName,
      handler: PlatformEventHandler<TName>
    ) {
      const eventListeners = listeners.get(eventName) ?? new Set<Listener>();
      eventListeners.add(handler as Listener);
      listeners.set(eventName, eventListeners);

      return () => {
        eventListeners.delete(handler as Listener);
      };
    }
  };
}
