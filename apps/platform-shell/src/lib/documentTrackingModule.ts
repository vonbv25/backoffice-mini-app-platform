export const documentTrackingApiBaseUrl =
  import.meta.env.VITE_DOCUMENT_TRACKING_API_BASE_URL?.replace(/\/$/, "") ?? "http://localhost:54321";

export const documentTrackingRemoteEntryUrl =
  import.meta.env.VITE_DOCUMENT_TRACKING_REMOTE_ENTRY_URL?.trim() ?? "http://127.0.0.1:5175/remoteEntry.js";
