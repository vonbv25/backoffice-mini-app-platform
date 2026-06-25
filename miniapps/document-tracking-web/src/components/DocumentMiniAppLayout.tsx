import { NavLink, Outlet } from "react-router-dom";
import type { PlatformRuntimeContext } from "../runtime/platformRuntime";

const navigationItems = [
  { label: "Dashboard", to: "/" },
  { label: "Documents", to: "/documents" },
  { label: "Review Board", to: "/review" },
  { label: "Reports", to: "/reports" }
];

type DocumentMiniAppLayoutProps = {
  platformContext: PlatformRuntimeContext;
};

function getNavigationTarget(target: string, platformContext: PlatformRuntimeContext) {
  if (!platformContext.app.runningInsidePlatform) {
    return target;
  }

  return target === "/" ? `/apps/${platformContext.app.appKey}` : `/apps/${platformContext.app.appKey}${target}`;
}

export function DocumentMiniAppLayout({ platformContext }: DocumentMiniAppLayoutProps) {
  return (
    <div className="document-mini-app">
      <aside className="document-side-panel">
        <div className="document-brand">
          <span className="document-brand-mark" aria-hidden="true">D</span>
          <div>
            <span className="document-brand-title">{platformContext.app.name}</span>
            <span className="document-brand-subtitle">Controlled document flow</span>
          </div>
        </div>

        <nav aria-label="Document Tracking navigation">
          {navigationItems.map((item) => (
            <NavLink
              key={item.to}
              to={getNavigationTarget(item.to, platformContext)}
              end={item.to === "/"}
            >
              {item.label}
            </NavLink>
          ))}
        </nav>

        <div className="document-api-panel">
          <span>Business unit</span>
          <strong>{platformContext.businessUnit?.name ?? "Local preview"}</strong>
          <code>{platformContext.app.apiBaseUrl}</code>
        </div>
      </aside>

      <main className="document-content">
        <div className="document-content-shell">
          <header className="document-module-banner">
            <div>
              <span className="document-section-kicker">Document operations</span>
              <h1>{platformContext.app.name}</h1>
              <p>Track intake, review, approvals, rejections, and archive readiness from one focused workspace.</p>
            </div>
            <div className="document-platform-indicator" role="status">
              {platformContext.app.runningInsidePlatform ? "Platform runtime" : "Local preview"}
            </div>
          </header>
          <Outlet />
        </div>
      </main>
    </div>
  );
}
