import { NavLink, Outlet } from "react-router-dom";
import type { PlatformRuntimeContext } from "../runtime/platformRuntime";

const navigationItems = [
  { label: "Overview", to: "/" },
  { label: "Purchase Requests", to: "/requests" },
  { label: "Pending Approvals", to: "/approvals", badge: "3" },
  { label: "Vendors", to: "/vendors" },
  { label: "Reports", to: "/reports" },
  { label: "Settings", to: "/settings" }
];

type MiniAppLayoutProps = {
  platformContext: PlatformRuntimeContext;
};

function getNavigationTarget(target: string, platformContext: PlatformRuntimeContext) {
  if (!platformContext.app.runningInsidePlatform) {
    return target;
  }

  return target === "/" ? `/apps/${platformContext.app.appKey}` : `/apps/${platformContext.app.appKey}${target}`;
}

export function MiniAppLayout({ platformContext }: MiniAppLayoutProps) {
  return (
    <div className="procurement-mini-app">
      <aside className="procurement-side-panel">
        <div className="procurement-brand">
          <span className="procurement-brand-mark" aria-hidden="true">P</span>
          <div>
            <span className="procurement-brand-title">{platformContext.app.name}</span>
            <span className="procurement-brand-subtitle">Mini-app workspace</span>
          </div>
        </div>

        <div className="procurement-nav-label">{platformContext.app.name} Navigation</div>

        <nav aria-label="Procurement navigation">
          {navigationItems.map((item) => (
            <NavLink
              key={item.to}
              to={getNavigationTarget(item.to, platformContext)}
              end={item.to === "/"}
            >
              <span>{item.label}</span>
              {item.badge ? <span className="procurement-nav-badge">{item.badge}</span> : null}
            </NavLink>
          ))}
        </nav>

        <div className="procurement-api-panel">
          <span>Platform runtime</span>
          <strong>{platformContext.app.runningInsidePlatform ? "Inside shell" : "Local preview"}</strong>
          <code>{platformContext.app.apiBaseUrl}</code>
        </div>
      </aside>

      <main className="procurement-content">
        <div className="procurement-content-shell">
          <div className="procurement-module-banner">
            <div>
              <span className="procurement-section-kicker">Corporate Services</span>
              <h1>{platformContext.app.name}</h1>
              <p>The platform top bar stays global; this left navigation belongs to the Procurement module.</p>
            </div>
            <div className="procurement-platform-indicator" role="status">
              {platformContext.businessUnit?.name ?? "Business unit context"}
            </div>
          </div>
          <Outlet />
        </div>
      </main>
    </div>
  );
}
