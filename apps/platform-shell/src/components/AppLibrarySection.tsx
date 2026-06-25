import type { ReactNode } from "react";
import type { AvailableApp } from "../lib/platformApi";
import { AppGlyph } from "./AppVisual";
import { Button, SearchField, StateMessage, StatusBadge } from "./ui";

type AppLibrarySectionProps = {
  apps: AvailableApp[];
  emptyAction?: ReactNode;
  isLoading: boolean;
  onAddShortcut: (app: AvailableApp) => void;
  onOpen: (app: AvailableApp) => void;
  pendingShortcutAppId?: string;
  searchTerm: string;
  shortcutAppIds: Set<string>;
  onSearchChange: (value: string) => void;
};

export function AppLibrarySection({
  apps,
  emptyAction,
  isLoading,
  onAddShortcut,
  onOpen,
  pendingShortcutAppId,
  searchTerm,
  shortcutAppIds,
  onSearchChange
}: AppLibrarySectionProps) {
  return (
    <section className="reference-library-panel app-library-panel" id="app-library">
      <div className="reference-section-title app-library-title">
        <div>
          <h2>App Library</h2>
          <p>Open apps from here, or add them to App Shortcuts.</p>
        </div>
        <StatusBadge tone={apps.length > 0 ? "success" : "neutral"}>
          {isLoading && apps.length === 0 ? "Loading" : `${apps.length} apps`}
        </StatusBadge>
      </div>

      <SearchField
        className="app-library-search"
        label="Search App Library"
        placeholder="Search App Library"
        value={searchTerm}
        onChange={onSearchChange}
      />

      {apps.length > 0 ? (
        <div className="reference-library-grid">
          {apps.map((app) => (
            <article
              className="reference-market-card reference-library-card"
              key={app.id}
            >
              <div className="app-library-card-head">
                <AppGlyph app={app} size={34} />
                <StatusBadge tone={shortcutAppIds.has(app.id) ? "info" : "success"}>
                  {shortcutAppIds.has(app.id) ? "In shortcuts" : "In App Library"}
                </StatusBadge>
              </div>
              <h3>{app.name}</h3>
              <p>{app.description}</p>
              <div className="reference-market-actions">
                <Button variant="primary" onClick={() => onOpen(app)}>
                  Open
                </Button>
                <Button
                  variant="secondary"
                  disabled={shortcutAppIds.has(app.id) || pendingShortcutAppId === app.id}
                  onClick={() => onAddShortcut(app)}
                >
                  {shortcutAppIds.has(app.id)
                    ? "In shortcuts"
                    : pendingShortcutAppId === app.id
                      ? "Adding..."
                      : "Add shortcut"}
                </Button>
              </div>
            </article>
          ))}
        </div>
      ) : (
        <StateMessage
          action={!isLoading && !searchTerm.trim() ? emptyAction : undefined}
          className="app-library-empty"
          title={isLoading ? "Loading your App Library" : searchTerm.trim() ? "No apps found" : "Your App Library is empty"}
          variant={isLoading ? "loading" : "empty"}
        >
          {isLoading
            ? "Fetching apps that are already added to your library."
            : searchTerm.trim()
              ? "No apps match your search."
              : "Add apps from Marketplace before they can appear here."}
        </StateMessage>
      )}
    </section>
  );
}
