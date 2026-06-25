import { federation } from "@module-federation/vite";
import react from "@vitejs/plugin-react";
import { defineConfig, loadEnv } from "vite";

export default defineConfig(({ mode }) => {
  const env = loadEnv(mode, ".", "");

  return {
    base: env.VITE_BASE_PATH ?? "/",
    plugins: [
      react(),
      federation({
        name: "documentTrackingWeb",
        filename: "remoteEntry.js",
        dts: false,
        exposes: {
          "./DocumentTrackingApp": "./src/remote/DocumentTrackingApp.tsx",
          "./widgets/DocumentStatusSummary": "./src/widgets/DocumentStatusSummaryWidget.tsx",
          "./widgets/DocumentAging": "./src/widgets/DocumentAgingWidget.tsx"
        },
        shared: ["react", "react-dom", "react-router-dom"]
      })
    ],
    server: {
      port: 5175,
      strictPort: true,
      origin: "http://127.0.0.1:5175"
    },
    build: {
      target: "chrome89"
    }
  };
});
