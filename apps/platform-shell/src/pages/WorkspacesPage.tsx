import { useCallback, useEffect, useMemo, useRef, useState } from "react";
import { useNavigate, useOutletContext, useSearchParams } from "react-router-dom";
import { GridStack, type GridStackNode } from "gridstack";
import "gridstack/dist/gridstack.min.css";
import { Icon, type IconName } from "../components/Icon";
import { WidgetRemoteRenderer } from "../components/WidgetRemoteRenderer";
import { Button, StateMessage, StatusBadge } from "../components/ui";
import {
  addWorkspaceWidget,
  createWorkspace,
  deleteWorkspace,
  deleteWorkspaceShare,
  deleteWorkspaceWidget,
  getWidgetLibrary,
  getWorkspace,
  listWorkspaces,
  setHomeWorkspace,
  shareWorkspace,
  updateWorkspace,
  updateWorkspaceWidget,
  type WidgetLibraryItem,
  type Workspace,
  type WorkspaceShare,
  type WorkspaceWidget
} from "../lib/platformApi";
import type { ShellOutletContext } from "../components/ShellLayout";

type InspectorTab = "widgets" | "properties";

export function WorkspacesPage() {
  const navigate = useNavigate();
  const [searchParams, setSearchParams] = useSearchParams();
  const { currentUser } = useOutletContext<ShellOutletContext>();
  const [workspaces, setWorkspaces] = useState<Workspace[]>([]);
  const [widgetLibrary, setWidgetLibrary] = useState<WidgetLibraryItem[]>([]);
  const [selectedWorkspaceId, setSelectedWorkspaceId] = useState<string>();
  const [selectedWorkspaceWidgetId, setSelectedWorkspaceWidgetId] = useState<string>();
  const [newWorkspaceName, setNewWorkspaceName] = useState("My Workspace");
  const [renameValue, setRenameValue] = useState("");
  const [shareTargetType, setShareTargetType] = useState<"BusinessUnit" | "Team">("Team");
  const [shareTargetId, setShareTargetId] = useState("");
  const [shareAccessLevel, setShareAccessLevel] = useState<"view" | "edit">("view");
  const [inspectorTab, setInspectorTab] = useState<InspectorTab>("widgets");
  const [workspaceSearchTerm, setWorkspaceSearchTerm] = useState("");
  const [widgetSearchTerm, setWidgetSearchTerm] = useState("");
  const [configText, setConfigText] = useState("{}");
  const [isPreviewMode, setIsPreviewMode] = useState(false);
  const [isMoreMenuOpen, setIsMoreMenuOpen] = useState(false);
  const [isLoading, setIsLoading] = useState(true);
  const [statusMessage, setStatusMessage] = useState<string>();
  const [errorMessage, setErrorMessage] = useState<string>();
  const gridElementRef = useRef<HTMLDivElement | null>(null);
  const gridInstanceRef = useRef<GridStack | null>(null);
  const layoutUpdateTimersRef = useRef<Map<string, number>>(new Map());

  const selectedWorkspace = useMemo(
    () => workspaces.find((workspace) => workspace.id === selectedWorkspaceId) ?? workspaces[0],
    [selectedWorkspaceId, workspaces]
  );
  const selectedWidget = useMemo(
    () => selectedWorkspace?.widgets.find((widget) => widget.id === selectedWorkspaceWidgetId),
    [selectedWorkspace?.widgets, selectedWorkspaceWidgetId]
  );
  const shouldHighlightWidgetLibrary = searchParams.get("focus") === "widget-library";
  const canEditSelectedWorkspace = selectedWorkspace?.currentUserAccessLevel === "edit";
  const canOwnSelectedWorkspace = selectedWorkspace?.isOwner ?? false;
  const canEditCanvas = Boolean(canEditSelectedWorkspace && !isPreviewMode);
  const normalizedWorkspaceSearchTerm = workspaceSearchTerm.trim().toLowerCase();
  const normalizedWidgetSearchTerm = widgetSearchTerm.trim().toLowerCase();
  const filteredWorkspaces = useMemo(
    () =>
      workspaces.filter((workspace) => {
        if (!normalizedWorkspaceSearchTerm) {
          return true;
        }

        return `${workspace.name} ${workspace.currentUserAccessLevel}`.toLowerCase().includes(normalizedWorkspaceSearchTerm);
      }),
    [normalizedWorkspaceSearchTerm, workspaces]
  );
  const ownedWorkspaces = filteredWorkspaces.filter((workspace) => workspace.isOwner);
  const sharedWorkspaces = filteredWorkspaces.filter((workspace) => !workspace.isOwner);
  const filteredWidgetLibrary = useMemo(
    () =>
      widgetLibrary.filter((widget) => {
        if (!normalizedWidgetSearchTerm) {
          return true;
        }

        return `${widget.name} ${widget.description} ${widget.appName}`.toLowerCase().includes(normalizedWidgetSearchTerm);
      }),
    [normalizedWidgetSearchTerm, widgetLibrary]
  );
  const availableShareTargets = useMemo(() => {
    if (!currentUser || !selectedWorkspace) {
      return [];
    }

    if (shareTargetType === "BusinessUnit") {
      return currentUser.businessUnits
        .filter((businessUnit) => businessUnit.id === selectedWorkspace.businessUnitId)
        .map((businessUnit) => ({ id: businessUnit.id, name: businessUnit.name }));
    }

    return currentUser.teams
      .filter((team) => team.businessUnitId === selectedWorkspace.businessUnitId)
      .map((team) => ({ id: team.id, name: team.name }));
  }, [currentUser, selectedWorkspace, shareTargetType]);

  const loadWorkspaceData = useCallback(
    async (nextSelectedWorkspaceId?: string, signal?: AbortSignal) => {
      const [loadedWorkspaces, loadedWidgets] = await Promise.all([
        listWorkspaces(signal),
        getWidgetLibrary(signal)
      ]);

      setWorkspaces(loadedWorkspaces);
      setWidgetLibrary(loadedWidgets);

      const requestedWorkspaceId = nextSelectedWorkspaceId ?? searchParams.get("workspaceId") ?? undefined;
      const homeWorkspaceId = loadedWorkspaces.find((workspace) => workspace.isHome)?.id;
      let nextSelection = homeWorkspaceId ?? loadedWorkspaces[0]?.id;
      if (requestedWorkspaceId && loadedWorkspaces.some((workspace) => workspace.id === requestedWorkspaceId)) {
        nextSelection = requestedWorkspaceId;
      }
      setSelectedWorkspaceId(nextSelection);
      if (nextSelection && nextSelection !== searchParams.get("workspaceId")) {
        const nextParams: Record<string, string> = { workspaceId: nextSelection };
        const focus = searchParams.get("focus");
        if (focus) {
          nextParams.focus = focus;
        }
        setSearchParams(nextParams, { replace: true });
      }

      const selected = loadedWorkspaces.find((workspace) => workspace.id === nextSelection) ?? loadedWorkspaces[0];
      setRenameValue(selected?.name ?? "");
    },
    [searchParams, setSearchParams]
  );

  useEffect(() => {
    const controller = new AbortController();

    setIsLoading(true);
    loadWorkspaceData(undefined, controller.signal)
      .catch((error: unknown) => {
        if (!controller.signal.aborted) {
          setErrorMessage(error instanceof Error ? error.message : "Unable to load workspaces.");
        }
      })
      .finally(() => {
        if (!controller.signal.aborted) {
          setIsLoading(false);
        }
      });

    return () => controller.abort();
  }, [loadWorkspaceData]);

  useEffect(() => {
    setRenameValue(selectedWorkspace?.name ?? "");
    setIsMoreMenuOpen(false);
  }, [selectedWorkspace?.id, selectedWorkspace?.name]);

  useEffect(() => {
    setShareTargetId(availableShareTargets[0]?.id ?? "");
  }, [availableShareTargets]);

  useEffect(() => {
    if (!selectedWorkspace || selectedWorkspace.widgets.length === 0) {
      setSelectedWorkspaceWidgetId(undefined);
      return;
    }

    const stillExists = selectedWorkspace.widgets.some((widget) => widget.id === selectedWorkspaceWidgetId);
    if (!stillExists) {
      setSelectedWorkspaceWidgetId(selectedWorkspace.widgets[0].id);
    }
  }, [selectedWorkspace, selectedWorkspaceWidgetId]);

  useEffect(() => {
    setConfigText(JSON.stringify(selectedWidget?.config ?? {}, null, 2));
  }, [selectedWidget?.id, selectedWorkspace?.id]);

  useEffect(() => {
    const gridElement = gridElementRef.current;
    if (!gridElement || !selectedWorkspace) {
      return undefined;
    }

    gridInstanceRef.current?.destroy(false);
    const grid = GridStack.init(
      {
        cellHeight: 92,
        float: true,
        margin: 12,
        resizable: { handles: "se, e, s" },
        column: 12,
        staticGrid: !canEditCanvas
      },
      gridElement
    );
    gridInstanceRef.current = grid;

    grid.on("change", (_event, items = []) => {
      items.forEach((item) => {
        const element = item.el;
        const workspaceWidgetId = element?.getAttribute("data-workspace-widget-id");
        if (!workspaceWidgetId || !selectedWorkspace) {
          return;
        }

        scheduleLayoutPersist(selectedWorkspace.id, workspaceWidgetId, item);
      });
    });

    return () => {
      grid.destroy(false);
      gridInstanceRef.current = null;
    };
  }, [canEditCanvas, selectedWorkspace?.id, selectedWorkspace?.widgets.length]);

  useEffect(
    () => () => {
      layoutUpdateTimersRef.current.forEach((timerId) => window.clearTimeout(timerId));
      layoutUpdateTimersRef.current.clear();
    },
    []
  );

  const scheduleLayoutPersist = useCallback(
    (workspaceId: string, workspaceWidgetId: string, item: GridStackNode) => {
      if (!canEditCanvas) {
        return;
      }

      const existingTimer = layoutUpdateTimersRef.current.get(workspaceWidgetId);
      if (existingTimer) {
        window.clearTimeout(existingTimer);
      }

      const timerId = window.setTimeout(() => {
        layoutUpdateTimersRef.current.delete(workspaceWidgetId);
        updateWorkspaceWidget(workspaceId, workspaceWidgetId, {
          x: item.x ?? 0,
          y: item.y ?? 0,
          width: item.w ?? 4,
          height: item.h ?? 3
        })
          .then(() => {
            setStatusMessage("Workspace layout saved.");
          })
          .catch((error: unknown) => {
            setErrorMessage(error instanceof Error ? error.message : "Unable to save widget layout.");
          });
      }, 450);

      layoutUpdateTimersRef.current.set(workspaceWidgetId, timerId);
    },
    [canEditCanvas]
  );

  const selectWorkspace = (workspaceId: string) => {
    setSelectedWorkspaceId(workspaceId);
    setSearchParams({ workspaceId });
    setIsPreviewMode(false);
  };

  const selectWidget = (workspaceWidget: WorkspaceWidget) => {
    setSelectedWorkspaceWidgetId(workspaceWidget.id);
    setInspectorTab("properties");
  };

  const handleCreateWorkspace = async () => {
    if (!newWorkspaceName.trim()) {
      setErrorMessage("Workspace name is required.");
      return;
    }

    try {
      setErrorMessage(undefined);
      const created = await createWorkspace({
        name: newWorkspaceName.trim(),
        businessUnitId: currentUser?.businessUnits[0]?.id
      });
      setStatusMessage(`Created ${created.name}.`);
      await loadWorkspaceData(created.id);
    } catch (error) {
      setErrorMessage(error instanceof Error ? error.message : "Unable to create workspace.");
    }
  };

  const handleSaveChanges = async () => {
    if (!selectedWorkspace) {
      return;
    }

    if (!canEditSelectedWorkspace) {
      setErrorMessage("You need edit access to save this workspace.");
      return;
    }

    try {
      setErrorMessage(undefined);
      let didSave = false;
      const nextName = renameValue.trim();

      if (nextName && nextName !== selectedWorkspace.name) {
        await updateWorkspace(selectedWorkspace.id, { name: nextName });
        didSave = true;
      }

      if (selectedWidget) {
        const parsedConfig = JSON.parse(configText) as Record<string, unknown>;
        if (!parsedConfig || Array.isArray(parsedConfig) || typeof parsedConfig !== "object") {
          throw new Error("Widget config must be a JSON object.");
        }

        await updateWorkspaceWidget(selectedWorkspace.id, selectedWidget.id, { config: parsedConfig });
        didSave = true;
      }

      setStatusMessage(didSave ? "Workspace changes saved." : "Workspace is already up to date.");
      await loadWorkspaceData(selectedWorkspace.id);
    } catch (error) {
      setErrorMessage(error instanceof Error ? error.message : "Unable to save workspace changes.");
    }
  };

  const handleDeleteWorkspace = async () => {
    if (!selectedWorkspace) {
      return;
    }

    const confirmed = window.confirm(`Delete "${selectedWorkspace.name}"? This removes the workspace for everyone.`);
    if (!confirmed) {
      return;
    }

    try {
      setErrorMessage(undefined);
      await deleteWorkspace(selectedWorkspace.id);
      setStatusMessage(`Deleted ${selectedWorkspace.name}.`);
      await loadWorkspaceData(undefined);
    } catch (error) {
      setErrorMessage(error instanceof Error ? error.message : "Unable to delete workspace.");
    }
  };

  const handleSetHomeWorkspace = async () => {
    if (!selectedWorkspace) {
      return;
    }

    try {
      setErrorMessage(undefined);
      const updated = await setHomeWorkspace(selectedWorkspace.id);
      setStatusMessage(`${updated.name} is now your Home workspace.`);
      await loadWorkspaceData(updated.id);
    } catch (error) {
      setErrorMessage(error instanceof Error ? error.message : "Unable to set Home workspace.");
    }
  };

  const handleShareWorkspace = async () => {
    if (!selectedWorkspace || !shareTargetId) {
      setErrorMessage("Choose a share target first.");
      return;
    }

    try {
      setErrorMessage(undefined);
      const updated = await shareWorkspace(selectedWorkspace.id, {
        targetType: shareTargetType,
        targetId: shareTargetId,
        accessLevel: shareAccessLevel
      });
      setStatusMessage(`Shared ${updated.name}.`);
      await loadWorkspaceData(updated.id);
    } catch (error) {
      setErrorMessage(error instanceof Error ? error.message : "Unable to share workspace.");
    }
  };

  const handleRemoveShare = async (share: WorkspaceShare) => {
    if (!selectedWorkspace) {
      return;
    }

    try {
      setErrorMessage(undefined);
      const updated = await deleteWorkspaceShare(selectedWorkspace.id, share.id);
      setStatusMessage(`Removed share for ${share.targetName}.`);
      await loadWorkspaceData(updated.id);
    } catch (error) {
      setErrorMessage(error instanceof Error ? error.message : "Unable to remove workspace share.");
    }
  };

  const handleAddWidget = async (widget: WidgetLibraryItem) => {
    if (!selectedWorkspace) {
      setErrorMessage("Create a workspace before adding widgets.");
      return;
    }

    if (!canEditSelectedWorkspace) {
      setErrorMessage("You need edit access to add widgets.");
      return;
    }

    try {
      setErrorMessage(undefined);
      const added = await addWorkspaceWidget(selectedWorkspace.id, {
        widgetId: widget.id,
        x: 0,
        y: selectedWorkspace.widgets.length * 4,
        width: Math.min(12, Math.max(1, widget.defaultWidth)),
        height: Math.max(1, widget.defaultHeight),
        config: {}
      });
      setSelectedWorkspaceWidgetId(added.id);
      setInspectorTab("properties");
      setStatusMessage(`Added ${widget.name}.`);
      await loadWorkspaceData(selectedWorkspace.id);
    } catch (error) {
      setErrorMessage(error instanceof Error ? error.message : "Unable to add widget.");
    }
  };

  const handleRemoveWidget = async (workspaceWidget: WorkspaceWidget) => {
    if (!selectedWorkspace) {
      return;
    }

    if (!canEditSelectedWorkspace) {
      setErrorMessage("You need edit access to remove widgets.");
      return;
    }

    try {
      setErrorMessage(undefined);
      await deleteWorkspaceWidget(selectedWorkspace.id, workspaceWidget.id);
      if (selectedWorkspaceWidgetId === workspaceWidget.id) {
        setSelectedWorkspaceWidgetId(undefined);
      }
      setStatusMessage(`Removed ${workspaceWidget.name}.`);
      await loadWorkspaceData(selectedWorkspace.id);
    } catch (error) {
      setErrorMessage(error instanceof Error ? error.message : "Unable to remove widget.");
    }
  };

  const handleSaveSelectedWidgetConfig = async () => {
    if (!selectedWorkspace || !selectedWidget) {
      return;
    }

    try {
      const parsedConfig = JSON.parse(configText) as Record<string, unknown>;
      if (!parsedConfig || Array.isArray(parsedConfig) || typeof parsedConfig !== "object") {
        throw new Error("Widget config must be a JSON object.");
      }

      setErrorMessage(undefined);
      await updateWorkspaceWidget(selectedWorkspace.id, selectedWidget.id, { config: parsedConfig });
      setStatusMessage(`Updated ${selectedWidget.name} configuration.`);
      await loadWorkspaceData(selectedWorkspace.id);
    } catch (error) {
      setErrorMessage(error instanceof Error ? error.message : "Unable to save widget configuration.");
    }
  };

  const handleRefreshSelectedWorkspace = async () => {
    if (!selectedWorkspace) {
      return;
    }

    try {
      const updated = await getWorkspace(selectedWorkspace.id);
      setWorkspaces((items) => items.map((workspace) => (workspace.id === updated.id ? updated : workspace)));
      setStatusMessage("Workspace refreshed.");
    } catch (error) {
      setErrorMessage(error instanceof Error ? error.message : "Unable to refresh workspace.");
    }
  };

  return (
    <section className="workspace-studio-page">
      <div className="workspace-studio-notices">
        {errorMessage ? <StateMessage className="workspace-state-message" variant="error">{errorMessage}</StateMessage> : null}
        {statusMessage ? <StateMessage className="workspace-state-message" variant="success">{statusMessage}</StateMessage> : null}
      </div>

      <div className="workspace-studio-layout">
        <WorkspaceNavigator
          isLoading={isLoading}
          newWorkspaceName={newWorkspaceName}
          ownedWorkspaces={ownedWorkspaces}
          searchTerm={workspaceSearchTerm}
          selectedWorkspaceId={selectedWorkspace?.id}
          sharedWorkspaces={sharedWorkspaces}
          totalWorkspaceCount={workspaces.length}
          onCreateWorkspace={handleCreateWorkspace}
          onNewWorkspaceNameChange={setNewWorkspaceName}
          onSearchChange={setWorkspaceSearchTerm}
          onSelectWorkspace={selectWorkspace}
        />

        <main className={isPreviewMode ? "workspace-studio-center workspace-preview-mode" : "workspace-studio-center"}>
          {isLoading && !selectedWorkspace ? (
            <div className="workspace-empty-canvas workspace-studio-empty-canvas">
              <h2>Loading workspace studio</h2>
              <p>Preparing your workspace canvas and widget library.</p>
            </div>
          ) : selectedWorkspace ? (
            <>
              <div className="workspace-studio-header">
                <div className="workspace-title-stack">
                  <span className="workspace-builder-eyebrow">Workspace Builder</span>
                  <input
                    className="workspace-title-input"
                    value={renameValue}
                    onChange={(event) => setRenameValue(event.target.value)}
                    aria-label="Workspace title"
                    disabled={!canEditSelectedWorkspace}
                  />
                  <div className="workspace-title-meta-row">
                    {selectedWorkspace.isHome ? <StatusBadge tone="info">Home workspace</StatusBadge> : null}
                    <StatusBadge tone={selectedWorkspace.isOwner ? "success" : "neutral"}>
                      {selectedWorkspace.isOwner ? "Owned" : "Shared"}
                    </StatusBadge>
                    <span>{selectedWorkspace.currentUserAccessLevel} access</span>
                    <span>{selectedWorkspace.widgets.length} widgets</span>
                    <span>Saved {formatWorkspaceUpdated(selectedWorkspace.updatedAt)}</span>
                  </div>
                </div>

                <div className="workspace-editor-actions">
                  <button
                    className={isPreviewMode ? "workspace-editor-button active" : "workspace-editor-button"}
                    type="button"
                    onClick={() => setIsPreviewMode(true)}
                  >
                    <Icon name="eye" size={16} />
                    Preview
                  </button>
                  <button className="workspace-editor-button" type="button" onClick={() => setIsPreviewMode(false)}>
                    <Icon name="edit" size={16} />
                    Edit Layout
                  </button>
                  <button
                    className="workspace-editor-button primary"
                    type="button"
                    onClick={handleSaveChanges}
                    disabled={!canEditSelectedWorkspace}
                  >
                    <Icon name="save" size={16} />
                    Save Changes
                  </button>
                  <div className="workspace-more-menu">
                    <button
                      className="workspace-editor-button icon-only"
                      type="button"
                      onClick={() => setIsMoreMenuOpen((isOpen) => !isOpen)}
                      aria-expanded={isMoreMenuOpen}
                      aria-label="More workspace actions"
                    >
                      <Icon name="more" size={18} />
                    </button>
                    {isMoreMenuOpen ? (
                      <div className="workspace-more-popover">
                        <button type="button" onClick={handleRefreshSelectedWorkspace}>
                          Refresh workspace
                        </button>
                        <button type="button" onClick={handleSetHomeWorkspace} disabled={selectedWorkspace.isHome}>
                          {selectedWorkspace.isHome ? "Home workspace" : "Set as Home"}
                        </button>
                        <button type="button" onClick={() => setInspectorTab("properties")}>
                          Sharing settings
                        </button>
                        <button className="danger" type="button" onClick={handleDeleteWorkspace} disabled={!canOwnSelectedWorkspace}>
                          Delete workspace
                        </button>
                      </div>
                    ) : null}
                  </div>
                </div>
              </div>

              <div className="workspace-canvas-shell">
                <div className="workspace-canvas-strip">
                  <span>12-column workspace canvas</span>
                  <span className="workspace-mode-pill">{isPreviewMode ? "Preview mode" : canEditCanvas ? "Editing layout" : "View only"}</span>
                </div>

                {selectedWorkspace.widgets.length > 0 ? (
                  <div className="workspace-canvas-grid-wrap">
                    <div className="grid-stack workspace-grid-stack workspace-studio-grid" ref={gridElementRef}>
                      {selectedWorkspace.widgets.map((widget) => (
                        <div
                          key={widget.id}
                          className="grid-stack-item"
                          gs-x={String(widget.x)}
                          gs-y={String(widget.y)}
                          gs-w={String(widget.width)}
                          gs-h={String(widget.height)}
                          data-workspace-widget-id={widget.id}
                        >
                          <div
                            className={
                              widget.id === selectedWidget?.id
                                ? "grid-stack-item-content workspace-widget-card workspace-studio-widget-card selected"
                                : "grid-stack-item-content workspace-widget-card workspace-studio-widget-card"
                            }
                            onClick={() => selectWidget(widget)}
                            role="button"
                            tabIndex={0}
                            onKeyDown={(event) => {
                              if (event.key === "Enter" || event.key === " ") {
                                event.preventDefault();
                                selectWidget(widget);
                              }
                            }}
                          >
                            <div className="workspace-widget-card-header">
                              <div className="workspace-widget-title">
                                <span className="workspace-widget-icon">
                                  <Icon name={getWidgetIcon(widget)} size={17} />
                                </span>
                                <span>
                                  <strong>{widget.name}</strong>
                                  <em>{widget.appName}</em>
                                </span>
                              </div>
                              <div className="workspace-widget-actions">
                                <button
                                  className="workspace-widget-action"
                                  type="button"
                                  onClick={(event) => {
                                    event.stopPropagation();
                                    selectWidget(widget);
                                  }}
                                  aria-label={`Configure ${widget.name}`}
                                  disabled={!canEditSelectedWorkspace}
                                >
                                  <Icon name="more" size={16} />
                                </button>
                                <button
                                  className="workspace-widget-remove"
                                  type="button"
                                  onClick={(event) => {
                                    event.stopPropagation();
                                    handleRemoveWidget(widget);
                                  }}
                                  aria-label={`Remove ${widget.name}`}
                                  disabled={!canEditSelectedWorkspace}
                                >
                                  <Icon name="x" size={16} />
                                </button>
                              </div>
                            </div>
                            <WidgetRemoteRenderer
                              workspaceId={selectedWorkspace.id}
                              businessUnitId={selectedWorkspace.businessUnitId}
                              widget={widget}
                              currentUser={currentUser}
                              onNavigate={navigate}
                            />
                            {!isPreviewMode ? <span className="workspace-resize-handle" aria-hidden="true" /> : null}
                          </div>
                        </div>
                      ))}
                    </div>
                    {!isPreviewMode ? <div className="workspace-drop-zone">Drop widgets from the library</div> : null}
                  </div>
                ) : (
                  <div className="workspace-empty-canvas workspace-studio-empty-canvas">
                    <h2>No widgets yet</h2>
                    <p>Add widgets from the library panel to build this workspace.</p>
                    <span>Widget drop zone</span>
                  </div>
                )}
              </div>
            </>
          ) : (
            <div className="workspace-empty-canvas workspace-studio-empty-canvas">
              <h2>Create a workspace</h2>
              <p>Your saved widget layout will appear here.</p>
            </div>
          )}
        </main>

        <WorkspaceInspector
          activeTab={inspectorTab}
          availableShareTargets={availableShareTargets}
          canEditSelectedWorkspace={Boolean(canEditSelectedWorkspace)}
          canOwnSelectedWorkspace={canOwnSelectedWorkspace}
          configText={configText}
          isHighlighted={shouldHighlightWidgetLibrary}
          selectedWidget={selectedWidget}
          selectedWorkspace={selectedWorkspace}
          shareAccessLevel={shareAccessLevel}
          shareTargetId={shareTargetId}
          shareTargetType={shareTargetType}
          widgetLibrary={filteredWidgetLibrary}
          widgetSearchTerm={widgetSearchTerm}
          onAddWidget={handleAddWidget}
          onConfigTextChange={setConfigText}
          onOpenMarketplace={() => navigate("/marketplace")}
          onRemoveShare={handleRemoveShare}
          onRemoveWidget={handleRemoveWidget}
          onSaveWidgetConfig={handleSaveSelectedWidgetConfig}
          onSetActiveTab={setInspectorTab}
          onShareAccessLevelChange={setShareAccessLevel}
          onShareTargetIdChange={setShareTargetId}
          onShareTargetTypeChange={setShareTargetType}
          onShareWorkspace={handleShareWorkspace}
          onWidgetSearchChange={setWidgetSearchTerm}
        />
      </div>
    </section>
  );
}

type WorkspaceNavigatorProps = {
  isLoading: boolean;
  newWorkspaceName: string;
  ownedWorkspaces: Workspace[];
  searchTerm: string;
  selectedWorkspaceId?: string;
  sharedWorkspaces: Workspace[];
  totalWorkspaceCount: number;
  onCreateWorkspace: () => void;
  onNewWorkspaceNameChange: (value: string) => void;
  onSearchChange: (value: string) => void;
  onSelectWorkspace: (workspaceId: string) => void;
};

function WorkspaceNavigator({
  isLoading,
  newWorkspaceName,
  ownedWorkspaces,
  searchTerm,
  selectedWorkspaceId,
  sharedWorkspaces,
  totalWorkspaceCount,
  onCreateWorkspace,
  onNewWorkspaceNameChange,
  onSearchChange,
  onSelectWorkspace
}: WorkspaceNavigatorProps) {
  return (
    <aside className="workspace-navigator">
      <div className="workspace-panel-heading">
        <div>
          <span>Workspace Navigator</span>
          <h2>Workspaces</h2>
        </div>
        <button className="workspace-panel-add" type="button" onClick={onCreateWorkspace} aria-label="Create workspace">
          <Icon name="plus" size={16} />
        </button>
      </div>

      <label className="workspace-studio-search">
        <Icon name="search" size={16} />
        <input
          value={searchTerm}
          onChange={(event) => onSearchChange(event.target.value)}
          placeholder="Search workspaces"
          type="search"
        />
      </label>

      <div className="workspace-create-row studio-create-row">
        <input
          value={newWorkspaceName}
          onChange={(event) => onNewWorkspaceNameChange(event.target.value)}
          aria-label="New workspace name"
        />
        <button className="workspace-editor-button icon-only primary" type="button" onClick={onCreateWorkspace} aria-label="Create workspace">
          <Icon name="plus" size={17} />
        </button>
      </div>

      <WorkspaceGroup
        emptyText={isLoading ? "Loading workspaces..." : "No owned workspaces found."}
        label="My Workspaces"
        selectedWorkspaceId={selectedWorkspaceId}
        workspaces={ownedWorkspaces}
        onSelectWorkspace={onSelectWorkspace}
      />

      <WorkspaceGroup
        emptyText={isLoading ? "Loading shared workspaces..." : "No shared workspaces found."}
        label="Shared With Me"
        selectedWorkspaceId={selectedWorkspaceId}
        workspaces={sharedWorkspaces}
        onSelectWorkspace={onSelectWorkspace}
      />

      {totalWorkspaceCount === 0 && !isLoading ? (
        <div className="workspace-empty-note compact">Create your first workspace, then add widgets from the library.</div>
      ) : null}
    </aside>
  );
}

type WorkspaceGroupProps = {
  emptyText: string;
  label: string;
  selectedWorkspaceId?: string;
  workspaces: Workspace[];
  onSelectWorkspace: (workspaceId: string) => void;
};

function WorkspaceGroup({ emptyText, label, selectedWorkspaceId, workspaces, onSelectWorkspace }: WorkspaceGroupProps) {
  return (
    <section className="workspace-nav-group">
      <div className="workspace-nav-group-title">{label}</div>
      <div className="workspace-list">
        {workspaces.length > 0 ? (
          workspaces.map((workspace) => (
            <button
              key={workspace.id}
              className={workspace.id === selectedWorkspaceId ? "workspace-list-item active" : "workspace-list-item"}
              type="button"
              onClick={() => onSelectWorkspace(workspace.id)}
            >
              <strong>{workspace.name}</strong>
              <span className="workspace-list-meta">
                <StatusBadge tone={workspace.isOwner ? "success" : "neutral"}>{workspace.isOwner ? "Owned" : "Shared"}</StatusBadge>
                <span>{workspace.widgets.length} widgets</span>
                {workspace.isHome ? <StatusBadge tone="info">Home</StatusBadge> : null}
              </span>
              <em>Updated {formatWorkspaceUpdated(workspace.updatedAt)}</em>
            </button>
          ))
        ) : (
          <div className="workspace-nav-empty">{emptyText}</div>
        )}
      </div>
    </section>
  );
}

type WorkspaceInspectorProps = {
  activeTab: InspectorTab;
  availableShareTargets: Array<{ id: string; name: string }>;
  canEditSelectedWorkspace: boolean;
  canOwnSelectedWorkspace: boolean;
  configText: string;
  isHighlighted: boolean;
  selectedWidget?: WorkspaceWidget;
  selectedWorkspace?: Workspace;
  shareAccessLevel: "view" | "edit";
  shareTargetId: string;
  shareTargetType: "BusinessUnit" | "Team";
  widgetLibrary: WidgetLibraryItem[];
  widgetSearchTerm: string;
  onAddWidget: (widget: WidgetLibraryItem) => void;
  onConfigTextChange: (value: string) => void;
  onOpenMarketplace: () => void;
  onRemoveShare: (share: WorkspaceShare) => void;
  onRemoveWidget: (workspaceWidget: WorkspaceWidget) => void;
  onSaveWidgetConfig: () => void;
  onSetActiveTab: (tab: InspectorTab) => void;
  onShareAccessLevelChange: (value: "view" | "edit") => void;
  onShareTargetIdChange: (value: string) => void;
  onShareTargetTypeChange: (value: "BusinessUnit" | "Team") => void;
  onShareWorkspace: () => void;
  onWidgetSearchChange: (value: string) => void;
};

function WorkspaceInspector({
  activeTab,
  availableShareTargets,
  canEditSelectedWorkspace,
  canOwnSelectedWorkspace,
  configText,
  isHighlighted,
  selectedWidget,
  selectedWorkspace,
  shareAccessLevel,
  shareTargetId,
  shareTargetType,
  widgetLibrary,
  widgetSearchTerm,
  onAddWidget,
  onConfigTextChange,
  onOpenMarketplace,
  onRemoveShare,
  onRemoveWidget,
  onSaveWidgetConfig,
  onSetActiveTab,
  onShareAccessLevelChange,
  onShareTargetIdChange,
  onShareTargetTypeChange,
  onShareWorkspace,
  onWidgetSearchChange
}: WorkspaceInspectorProps) {
  return (
    <aside className={isHighlighted ? "workspace-inspector workspace-inspector-focus" : "workspace-inspector"}>
      <div className="workspace-inspector-tabs" role="tablist" aria-label="Workspace inspector">
        <button className={activeTab === "widgets" ? "active" : ""} type="button" onClick={() => onSetActiveTab("widgets")}>
          Widgets
        </button>
        <button className={activeTab === "properties" ? "active" : ""} type="button" onClick={() => onSetActiveTab("properties")}>
          Properties
        </button>
      </div>

      {activeTab === "widgets" ? (
        <div className="workspace-inspector-content">
          <label className="workspace-studio-search compact">
            <Icon name="search" size={16} />
            <input
              value={widgetSearchTerm}
              onChange={(event) => onWidgetSearchChange(event.target.value)}
              placeholder="Search widgets"
              type="search"
            />
          </label>

          {widgetLibrary.length > 0 ? (
            <div className="workspace-widget-library-list">
              {widgetLibrary.map((widget) => (
                <article key={widget.id} className="workspace-widget-library-item studio-library-item">
                  <span className="library-icon">
                    <Icon name={getWidgetIcon(widget)} size={17} />
                  </span>
                  <div>
                    <strong>{widget.name}</strong>
                    <span>{widget.appName}</span>
                  </div>
                  <button className="workspace-library-add" type="button" onClick={() => onAddWidget(widget)} disabled={!canEditSelectedWorkspace}>
                    Add
                  </button>
                </article>
              ))}
            </div>
          ) : (
            <div className="workspace-empty-note">
              <p>No widgets are available yet.</p>
              <Button variant="secondary" onClick={onOpenMarketplace}>
                Browse Marketplace
              </Button>
            </div>
          )}
        </div>
      ) : (
        <div className="workspace-inspector-content">
          {selectedWidget ? (
            <>
              <div className="workspace-selected-card">
                <span className="workspace-selected-icon">
                  <Icon name={getWidgetIcon(selectedWidget)} size={22} />
                </span>
                <strong>{selectedWidget.name}</strong>
                <span>{selectedWidget.appName} widget</span>
              </div>

              <div className="workspace-property-grid">
                <div>
                  <span>Source</span>
                  <strong>{selectedWidget.appName}</strong>
                </div>
                <div>
                  <span>Size</span>
                  <strong>
                    {selectedWidget.width} x {selectedWidget.height}
                  </strong>
                </div>
                <div>
                  <span>Position</span>
                  <strong>
                    {selectedWidget.x}, {selectedWidget.y}
                  </strong>
                </div>
                <div>
                  <span>Access</span>
                  <strong>{selectedWidget.requiredPermission || "Platform"}</strong>
                </div>
              </div>

              <label className="workspace-field">
                Widget config
                <textarea
                  value={configText}
                  onChange={(event) => onConfigTextChange(event.target.value)}
                  disabled={!canEditSelectedWorkspace}
                  spellCheck={false}
                />
              </label>

              <div className="workspace-property-actions">
                <Button variant="primary" onClick={onSaveWidgetConfig} disabled={!canEditSelectedWorkspace}>
                  Save config
                </Button>
                <Button variant="danger" onClick={() => onRemoveWidget(selectedWidget)} disabled={!canEditSelectedWorkspace}>
                  Remove Widget
                </Button>
              </div>
            </>
          ) : (
            <div className="workspace-empty-note">Select a widget on the canvas to edit its properties.</div>
          )}

          {selectedWorkspace ? (
            <section className="workspace-sharing-panel studio-sharing-panel">
              <div className="workspace-sharing-header">
                <div>
                  <h3>Sharing</h3>
                  <p>Share this workspace with a team or the current business unit.</p>
                </div>
              </div>

              {canOwnSelectedWorkspace ? (
                <div className="workspace-share-form studio-share-form">
                  <select
                    value={shareTargetType}
                    onChange={(event) => onShareTargetTypeChange(event.target.value as "BusinessUnit" | "Team")}
                    aria-label="Share target type"
                  >
                    <option value="Team">Team</option>
                    <option value="BusinessUnit">Business unit</option>
                  </select>
                  <select
                    value={shareTargetId}
                    onChange={(event) => onShareTargetIdChange(event.target.value)}
                    aria-label="Share target"
                  >
                    {availableShareTargets.map((target) => (
                      <option key={target.id} value={target.id}>
                        {target.name}
                      </option>
                    ))}
                  </select>
                  <select
                    value={shareAccessLevel}
                    onChange={(event) => onShareAccessLevelChange(event.target.value as "view" | "edit")}
                    aria-label="Share access level"
                  >
                    <option value="view">View</option>
                    <option value="edit">Edit</option>
                  </select>
                  <Button variant="secondary" onClick={onShareWorkspace}>
                    Share
                  </Button>
                </div>
              ) : (
                <div className="workspace-empty-note compact">Only the owner can change sharing.</div>
              )}

              {selectedWorkspace.shares.length > 0 ? (
                <div className="workspace-share-list">
                  {selectedWorkspace.shares.map((share) => (
                    <div key={share.id} className="workspace-share-row">
                      <span>
                        <strong>{share.targetName}</strong>
                        <small>
                          {share.targetType} - {share.accessLevel}
                        </small>
                      </span>
                      {canOwnSelectedWorkspace ? (
                        <button className="text-danger-button" type="button" onClick={() => onRemoveShare(share)}>
                          Remove
                        </button>
                      ) : null}
                    </div>
                  ))}
                </div>
              ) : (
                <div className="workspace-empty-note compact">No shares yet.</div>
              )}
            </section>
          ) : null}
        </div>
      )}
    </aside>
  );
}

function formatWorkspaceMeta(workspace: Workspace) {
  const ownerLabel = workspace.isOwner ? "Owned" : "Shared";
  const homeLabel = workspace.isHome ? "Home workspace - " : "";
  return `${homeLabel}${ownerLabel} - ${workspace.currentUserAccessLevel} access - ${workspace.widgets.length} widgets - Last saved ${formatWorkspaceUpdated(workspace.updatedAt)}`;
}

function formatWorkspaceUpdated(updatedAt: string) {
  const updatedDate = new Date(updatedAt);
  if (Number.isNaN(updatedDate.getTime())) {
    return "Unknown";
  }

  const today = new Date();
  const startOfToday = new Date(today.getFullYear(), today.getMonth(), today.getDate()).getTime();
  const startOfUpdatedDate = new Date(updatedDate.getFullYear(), updatedDate.getMonth(), updatedDate.getDate()).getTime();
  const dayDifference = Math.round((startOfToday - startOfUpdatedDate) / 86_400_000);

  if (dayDifference === 0) {
    return "Today";
  }

  if (dayDifference === 1) {
    return "Yesterday";
  }

  return new Intl.DateTimeFormat(undefined, { month: "short", day: "numeric" }).format(updatedDate);
}

function getWidgetIcon(widget: WorkspaceWidget | WidgetLibraryItem): IconName {
  const label = `${widget.name} ${"widgetKey" in widget ? widget.widgetKey : ""}`.toLowerCase();

  if (label.includes("notification")) {
    return "bell";
  }

  if (label.includes("activity")) {
    return "wave";
  }

  if (label.includes("insight")) {
    return "bulb";
  }

  if (label.includes("task")) {
    return "task";
  }

  if (label.includes("approval")) {
    return "checkBox";
  }

  if (label.includes("procurement") || label.includes("purchase")) {
    return "cart";
  }

  return "box";
}
