import { useEffect, useMemo, useRef, useState } from "react";
import { useLocation, useNavigate } from "react-router-dom";
import { useAppShortcuts } from "../hooks/useAppShortcuts";
import type { AvailableApp } from "../lib/platformApi";
import { AppTile } from "./AppTile";
import { Icon } from "./Icon";

type AppLauncherOverlayProps = {
  isOpen: boolean;
  onClose: () => void;
};

export function AppLauncherOverlay({ isOpen, onClose }: AppLauncherOverlayProps) {
  const [searchTerm, setSearchTerm] = useState("");
  const searchInputRef = useRef<HTMLInputElement | null>(null);
  const navigate = useNavigate();
  const location = useLocation();
  const { apps, isLoading, errorMessage, refresh } = useAppShortcuts(isOpen);

  useEffect(() => {
    if (!isOpen) {
      setSearchTerm("");
      return;
    }

    const handleKeyDown = (event: KeyboardEvent) => {
      if (event.key === "Escape") {
        onClose();
      }
    };

    window.addEventListener("keydown", handleKeyDown);
    window.setTimeout(() => searchInputRef.current?.focus(), 0);
    return () => window.removeEventListener("keydown", handleKeyDown);
  }, [isOpen, onClose]);

  const filteredApps = useMemo(() => {
    const normalizedSearchTerm = searchTerm.trim().toLowerCase();
    if (!normalizedSearchTerm) {
      return apps;
    }

    return apps.filter((app) =>
      `${app.name} ${app.description}`.toLowerCase().includes(normalizedSearchTerm)
    );
  }, [apps, searchTerm]);

  const handleOpenApp = (app: AvailableApp) => {
    onClose();
    navigate(app.launchRoute);
  };

  const handleOpenMarketplace = () => {
    onClose();
    navigate("/apps#app-library");
  };

  if (!isOpen) {
    return null;
  }

  return (
    <div className="app-launcher-backdrop" onMouseDown={onClose}>
      <section
        className="app-launcher-overlay"
        aria-label="App shortcuts"
        onMouseDown={(event) => event.stopPropagation()}
      >
        <div className="app-launcher-header">
          <div>
            <h2>App Shortcuts</h2>
            <p>Open apps you saved as shortcuts.</p>
          </div>
          <button className="close-button" type="button" onClick={onClose} aria-label="Close app shortcuts">
            <Icon name="x" size={18} />
          </button>
        </div>

        <label className="app-search-wrap">
          <Icon name="search" size={18} />
          <input
            ref={searchInputRef}
            className="app-search"
            type="search"
            placeholder="Search apps"
            value={searchTerm}
            onChange={(event) => setSearchTerm(event.target.value)}
          />
        </label>

        {errorMessage ? (
          <div className="notice notice-error" role="alert">
            <span>{errorMessage}</span>
            <button className="text-button" type="button" onClick={refresh}>
              Retry
            </button>
          </div>
        ) : null}

        {isLoading && apps.length === 0 ? (
          <div className="app-launcher-empty" aria-busy="true">
            Loading your shortcuts...
          </div>
        ) : null}

        {!isLoading && !errorMessage && filteredApps.length === 0 ? (
          <div className="app-launcher-empty">
            {apps.length === 0 ? (
              <>
                <span>No App Shortcuts yet.</span>
                <button className="secondary-button" type="button" onClick={handleOpenMarketplace}>
                  Open App Library
                </button>
              </>
            ) : (
              "No shortcuts match your search."
            )}
          </div>
        ) : null}

        {filteredApps.length > 0 ? (
          <AppSection
            apps={filteredApps}
            currentPath={location.pathname}
            title="Shortcuts"
            onOpen={handleOpenApp}
          />
        ) : null}
      </section>
    </div>
  );
}

type AppSectionProps = {
  apps: AvailableApp[];
  currentPath: string;
  title: string;
  onOpen: (app: AvailableApp) => void;
};

function AppSection({
  apps,
  currentPath,
  title,
  onOpen
}: AppSectionProps) {
  return (
    <div className="app-launcher-section">
      <h3>{title}</h3>
      <div className="app-tile-grid">
        {apps.map((app) => (
          <AppTile
            key={app.id}
            app={app}
            isCurrent={currentPath === app.launchRoute || currentPath.startsWith(`${app.launchRoute}/`)}
            onOpen={onOpen}
          />
        ))}
      </div>
    </div>
  );
}
