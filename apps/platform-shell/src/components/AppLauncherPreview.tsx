import type { DragEvent } from "react";
import type { AvailableApp } from "../lib/platformApi";
import { AppGlyph } from "./AppVisual";
import { Icon } from "./Icon";

type AppLauncherPreviewProps = {
  apps: AvailableApp[];
  onOpen: (app: AvailableApp) => void;
  onRemove: (appId: string) => void;
  onReorder: (draggedAppId: string, targetAppId?: string) => void;
};

export function AppLauncherPreview({
  apps,
  onOpen,
  onRemove,
  onReorder
}: AppLauncherPreviewProps) {
  const handleDrop = (event: DragEvent, targetAppId?: string) => {
    const draggedAppId = event.dataTransfer.getData("text/plain");
    if (!draggedAppId) {
      return;
    }

    if (apps.some((app) => app.id === draggedAppId)) {
      onReorder(draggedAppId, targetAppId);
    }
  };

  return (
    <section className="reference-launcher-preview">
      <div className="reference-section-title launcher-preview-title">
        <div>
          <h2>App Shortcuts</h2>
          <p>Saved shortcuts appear on Home and in the top app bar shortcuts menu.</p>
        </div>
        <span>{apps.length === 1 ? "1 shortcut" : `${apps.length} shortcuts`}</span>
      </div>
      {apps.length > 0 ? (
        <div
          className="reference-launcher-box"
          onDragOver={(event) => {
            event.preventDefault();
            event.dataTransfer.dropEffect = "move";
          }}
          onDrop={(event) => {
            event.preventDefault();
            handleDrop(event);
          }}
        >
          {apps.map((app) => (
            <div
              className="reference-launcher-tile reference-launcher-sortable-tile"
              draggable
              key={app.id}
              onDragStart={(event) => {
                event.dataTransfer.effectAllowed = "move";
                event.dataTransfer.setData("text/plain", app.id);
              }}
              onDragOver={(event) => {
                event.preventDefault();
                event.dataTransfer.dropEffect = "move";
              }}
              onDrop={(event) => {
                event.preventDefault();
                handleDrop(event, app.id);
              }}
            >
              <button type="button" onClick={() => onOpen(app)}>
                <AppGlyph app={app} size={28} />
                <strong>{app.name}</strong>
              </button>
              <span className="reference-launcher-tile-handle" aria-hidden="true">
                Drag to reorder
              </span>
              <button
                className="reference-launcher-remove"
                type="button"
                aria-label={`Remove ${app.name} from App Shortcuts`}
                onClick={(event) => {
                  event.stopPropagation();
                  onRemove(app.id);
                }}
              >
                <Icon name="x" size={13} />
              </button>
            </div>
          ))}
        </div>
      ) : (
        <div className="reference-empty-state reference-launcher-dropzone">
          <strong>No App Shortcuts yet</strong>
          <span>Add shortcuts from App Library below. They will also appear on Home.</span>
        </div>
      )}
    </section>
  );
}
