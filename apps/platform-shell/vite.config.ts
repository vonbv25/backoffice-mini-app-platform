import { federation } from "@module-federation/vite";
import { defineConfig, loadEnv } from "vite";
import react from "@vitejs/plugin-react";

export default defineConfig(({ mode }) => {
  const env = loadEnv(mode, ".", "");
  const procurementRemoteEntryUrl =
    env.VITE_PROCUREMENT_REMOTE_ENTRY_URL ?? "http://127.0.0.1:5174/remoteEntry.js";
  const documentTrackingRemoteEntryUrl =
    env.VITE_DOCUMENT_TRACKING_REMOTE_ENTRY_URL ?? "http://127.0.0.1:5175/remoteEntry.js";
  const basePath = env.VITE_BASE_PATH ?? "/";

  return {
    base: basePath,
    plugins: [
      react(),
      federation({
        name: "platformShell",
        remotes: {
          procurementWeb: {
            type: "module",
            name: "procurementWeb",
            entry: procurementRemoteEntryUrl
          },
          documentTrackingWeb: {
            type: "module",
            name: "documentTrackingWeb",
            entry: documentTrackingRemoteEntryUrl
          }
        },
        shared: ["react", "react-dom", "react-router-dom"]
      })
    ],
    server: {
      port: 5173,
      strictPort: true
    },
    build: {
      target: "chrome89"
    }
  };
});
