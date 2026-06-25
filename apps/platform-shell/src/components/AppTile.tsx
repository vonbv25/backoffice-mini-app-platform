import type { AvailableApp } from "../lib/platformApi";
import { AppGlyph } from "./AppVisual";

type AppTileProps = {
  app: AvailableApp;
  isCurrent: boolean;
  onOpen: (app: AvailableApp) => void;
  actionLabel?: string;
  isActionLoading?: boolean;
  onAction?: (app: AvailableApp) => void;
};

export function AppTile({
  app,
  isCurrent,
  onOpen,
  actionLabel,
  isActionLoading = false,
  onAction
}: AppTileProps) {
  return (
    <article
      className={isCurrent ? "app-tile app-tile-current" : "app-tile"}
      aria-current={isCurrent ? "page" : undefined}
    >
      <button className="app-tile-open" type="button" onClick={() => onOpen(app)}>
        <span className="app-tile-icon" aria-hidden="true">
          <AppGlyph app={app} size={22} />
        </span>
        <span className="app-tile-copy">
          <span className="app-tile-name">{app.name}</span>
          <span className="app-tile-description">{app.description}</span>
        </span>
      </button>
      {actionLabel && onAction ? (
        <button
          className="app-tile-action"
          type="button"
          disabled={isActionLoading}
          onClick={() => onAction(app)}
        >
          {isActionLoading ? "Saving..." : actionLabel}
        </button>
      ) : null}
    </article>
  );
}
