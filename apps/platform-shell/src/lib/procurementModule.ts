export const procurementApiBaseUrl =
  import.meta.env.VITE_PROCUREMENT_API_BASE_URL?.replace(/\/$/, "") ?? "http://localhost:54319";

export const procurementRemoteEntryUrl =
  import.meta.env.VITE_PROCUREMENT_REMOTE_ENTRY_URL?.trim() ?? "http://127.0.0.1:5174/remoteEntry.js";
