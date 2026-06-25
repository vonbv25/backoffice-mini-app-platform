import type { AvailableApp } from "../lib/platformApi";
import { AppGlyph } from "./AppVisual";
import { Button, StatusBadge } from "./ui";

type MarketplaceAppCardProps = {
  app: AvailableApp;
  isUpdating: boolean;
  onOpen?: (app: AvailableApp) => void;
  onToggleLibrary: (app: AvailableApp) => void;
};

export function MarketplaceAppCard({
  app,
  isUpdating,
  onOpen,
  onToggleLibrary
}: MarketplaceAppCardProps) {
  return (
    <article className="reference-market-card">
      <div className="reference-market-card-main">
        <AppGlyph app={app} size={34} />
        <div>
          <h3>{app.name}</h3>
          <p>{app.description}</p>
        </div>
      </div>
      <StatusBadge tone={app.isAdded ? "success" : "info"}>
        {app.isAdded ? "Added" : "Available"}
      </StatusBadge>
      <dl className="reference-market-meta">
        <div>
          <dt>Category</dt>
          <dd>{app.category || "Uncategorized"}</dd>
        </div>
        <div>
          <dt>Install</dt>
          <dd>{app.installationStatus === "Installed" ? "Installed by Admin" : "Not installed"}</dd>
        </div>
      </dl>
      <div className="reference-market-actions">
        {app.isAdded && onOpen ? (
          <Button size="sm" variant="secondary" onClick={() => onOpen(app)}>
            Open
          </Button>
        ) : null}
        <Button
          size="sm"
          variant={app.isAdded ? "secondary" : "primary"}
          disabled={isUpdating}
          onClick={() => onToggleLibrary(app)}
        >
          {isUpdating ? "Saving..." : app.isAdded ? "Remove" : "Add module"}
        </Button>
      </div>
    </article>
  );
}
