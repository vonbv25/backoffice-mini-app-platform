import { useNavigate } from "react-router-dom";
import { useAppShortcuts } from "../hooks/useAppShortcuts";
import type { AvailableApp } from "../lib/platformApi";
import { AppGlyph } from "./AppVisual";
import { Icon } from "./Icon";

export function AppShortcutRow() {
  const navigate = useNavigate();
  const { apps, isLoading, errorMessage } = useAppShortcuts(true);

  const openApp = (app: AvailableApp) => {
    navigate(app.launchRoute);
  };

  return (
    <section className="reference-apps-strip" aria-label="App Shortcuts">
      <div className="reference-apps-head">
        <h2>App Shortcuts</h2>
        <button type="button" onClick={() => navigate("/apps")}>
          Manage shortcuts
        </button>
      </div>

      {errorMessage ? <div className="notice notice-error">{errorMessage}</div> : null}

      <div className="reference-app-row" aria-busy={isLoading && apps.length === 0}>
        {apps.map((app) => (
          <button className="reference-app-tile" type="button" key={app.id} onClick={() => openApp(app)}>
            <AppGlyph app={app} size={30} />
            <span className="reference-app-label">{app.name}</span>
          </button>
        ))}
        <button className="reference-app-tile reference-add-app" type="button" onClick={() => navigate("/apps#app-library")}>
          <span className="app-glyph">
            <Icon name="plus" size={30} />
          </span>
          <span className="reference-app-label">{apps.length === 0 && isLoading ? "Loading" : "Add shortcut"}</span>
        </button>
      </div>
    </section>
  );
}
