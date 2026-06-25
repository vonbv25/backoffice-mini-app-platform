import type { PlatformRuntimeContext } from "../runtime/platformRuntime";

type SettingsPageProps = {
  platformContext: PlatformRuntimeContext;
};

export function SettingsPage({ platformContext }: SettingsPageProps) {
  return (
    <section className="procurement-page">
      <div className="procurement-page-heading">
        <span className="procurement-section-kicker">Module settings</span>
        <h2>Settings</h2>
        <p>Runtime context, permissions, and mini-app configuration are visible here for local validation.</p>
      </div>

      <div className="procurement-panel">
        <h2>Runtime context</h2>
        <dl className="procurement-definition-list">
          <div>
            <dt>User</dt>
            <dd>{platformContext.currentUser.displayName}</dd>
          </div>
          <div>
            <dt>Business unit</dt>
            <dd>{platformContext.businessUnit?.name ?? "Not selected"}</dd>
          </div>
          <div>
            <dt>Module scope</dt>
            <dd>{platformContext.app.moduleScope}</dd>
          </div>
          <div>
            <dt>Permissions</dt>
            <dd>{platformContext.permissions.join(", ") || "None"}</dd>
          </div>
        </dl>
      </div>
    </section>
  );
}
