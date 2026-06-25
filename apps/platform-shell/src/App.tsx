import { Navigate, Outlet, Route, Routes } from "react-router-dom";
import { ShellLayout } from "./components/ShellLayout";
import { AdminPage } from "./pages/AdminPage";
import { AppsPage } from "./pages/AppsPage";
import { DocumentTrackingRemotePage } from "./pages/DocumentTrackingRemotePage";
import { HomePage } from "./pages/HomePage";
import { MarketplacePage } from "./pages/MarketplacePage";
import { ProcurementRemotePage } from "./pages/ProcurementRemotePage";
import { WorkspacesPage } from "./pages/WorkspacesPage";

export default function App() {
  return (
    <Routes>
      <Route element={<ShellLayout />}>
        <Route index element={<HomePage />} />
        <Route path="apps" element={<Outlet />}>
          <Route index element={<AppsPage />} />
          <Route path="procurement/*" element={<ProcurementRemotePage />} />
          <Route path="document-tracking/*" element={<DocumentTrackingRemotePage />} />
        </Route>
        <Route path="marketplace" element={<MarketplacePage />} />
        <Route path="workspaces" element={<WorkspacesPage />} />
        <Route path="admin" element={<AdminPage />} />
        <Route path="*" element={<Navigate to="/" replace />} />
      </Route>
    </Routes>
  );
}
