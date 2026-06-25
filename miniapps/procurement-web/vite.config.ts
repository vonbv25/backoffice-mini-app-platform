import { federation } from "@module-federation/vite";
import { defineConfig, loadEnv } from "vite";
import react from "@vitejs/plugin-react";

export default defineConfig(({ mode }) => {
  const env = loadEnv(mode, ".", "");

  return {
    base: env.VITE_BASE_PATH ?? "/",
    plugins: [
      react(),
      federation({
        name: "procurementWeb",
        filename: "remoteEntry.js",
        dts: false,
        exposes: {
          "./ProcurementApp": "./src/remote/ProcurementApp.tsx",
          "./widgets/PendingApprovals": "./src/widgets/PendingApprovalsWidget.tsx",
          "./widgets/MyPurchaseRequests": "./src/widgets/MyPurchaseRequestsWidget.tsx",
          "./widgets/RequestStatus": "./src/widgets/RequestStatusWidget.tsx",
          "./widgets/SpendTrend": "./src/widgets/SpendTrendWidget.tsx"
        },
        shared: ["react", "react-dom", "react-router-dom"]
      })
    ],
    server: {
      port: 5174,
      strictPort: true,
      origin: "http://127.0.0.1:5174"
    },
    build: {
      target: "chrome89"
    }
  };
});
