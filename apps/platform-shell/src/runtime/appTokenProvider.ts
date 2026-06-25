import type { AppTokenIssueResponse } from "../lib/platformApi";

export type AppTokenMetadata = Omit<AppTokenIssueResponse, "accessToken">;

type AppTokenProviderOptions = {
  appId: string;
  refreshBeforeExpiryMs?: number;
  requestToken(appId: string, signal?: AbortSignal): Promise<AppTokenIssueResponse>;
  onTokenUpdated?(metadata: AppTokenMetadata): void;
  onRefreshError?(error: unknown): void;
};

export class InMemoryAppTokenProvider {
  private readonly refreshBeforeExpiryMs: number;
  private readonly appId: string;
  private readonly requestToken: AppTokenProviderOptions["requestToken"];
  private readonly onTokenUpdated?: AppTokenProviderOptions["onTokenUpdated"];
  private readonly onRefreshError?: AppTokenProviderOptions["onRefreshError"];
  private token: AppTokenIssueResponse | null = null;
  private inFlight: Promise<string> | null = null;
  private refreshTimerId: number | null = null;
  private sessionId = 0;

  constructor(options: AppTokenProviderOptions) {
    this.appId = options.appId;
    this.requestToken = options.requestToken;
    this.onTokenUpdated = options.onTokenUpdated;
    this.onRefreshError = options.onRefreshError;
    this.refreshBeforeExpiryMs = options.refreshBeforeExpiryMs ?? 60_000;
  }

  start(signal?: AbortSignal) {
    this.sessionId += 1;
    return this.refresh(signal, this.sessionId);
  }

  stop() {
    this.sessionId += 1;
    this.inFlight = null;
    this.clearRefreshTimer();
  }

  getAppToken() {
    if (this.token && !this.shouldRefresh(this.token)) {
      return Promise.resolve(this.token.accessToken);
    }

    return this.refresh(undefined, this.sessionId);
  }

  private refresh(signal: AbortSignal | undefined, sessionId: number) {
    if (this.inFlight) {
      return this.inFlight;
    }

    this.inFlight = this.requestToken(this.appId, signal)
      .then((token) => {
        if (sessionId === this.sessionId) {
          this.token = token;
          this.onTokenUpdated?.(toMetadata(token));
          this.scheduleRefresh(token, sessionId);
        }

        return token.accessToken;
      })
      .finally(() => {
        if (sessionId === this.sessionId) {
          this.inFlight = null;
        }
      });

    return this.inFlight;
  }

  private scheduleRefresh(token: AppTokenIssueResponse, sessionId: number) {
    this.clearRefreshTimer();

    const expiresAtMs = Date.parse(token.expiresAt);
    if (Number.isNaN(expiresAtMs)) {
      return;
    }

    const delayMs = Math.max(0, expiresAtMs - Date.now() - this.getRefreshLeadMs(token));
    this.refreshTimerId = window.setTimeout(() => {
      if (sessionId !== this.sessionId) {
        return;
      }

      void this.refresh(undefined, sessionId).catch((error: unknown) => {
        if (sessionId === this.sessionId) {
          this.onRefreshError?.(error);
        }
      });
    }, delayMs);
  }

  private shouldRefresh(token: AppTokenIssueResponse) {
    const expiresAtMs = Date.parse(token.expiresAt);
    return Number.isNaN(expiresAtMs) || expiresAtMs - Date.now() <= this.getRefreshLeadMs(token);
  }

  private getRefreshLeadMs(token: AppTokenIssueResponse) {
    const tokenLifetimeMs = Math.max(0, token.expiresInSeconds * 1_000);
    if (tokenLifetimeMs === 0) {
      return this.refreshBeforeExpiryMs;
    }

    return Math.min(this.refreshBeforeExpiryMs, Math.max(5_000, Math.floor(tokenLifetimeMs * 0.2)));
  }

  private clearRefreshTimer() {
    if (this.refreshTimerId === null) {
      return;
    }

    window.clearTimeout(this.refreshTimerId);
    this.refreshTimerId = null;
  }
}

function toMetadata(token: AppTokenIssueResponse): AppTokenMetadata {
  const { accessToken: _accessToken, ...metadata } = token;
  return metadata;
}
