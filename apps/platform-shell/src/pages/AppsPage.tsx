import { useEffect, useMemo, useState } from "react";
import { useLocation, useNavigate } from "react-router-dom";
import { AppLauncherPreview } from "../components/AppLauncherPreview";
import { AppLibrarySection } from "../components/AppLibrarySection";
import { Icon } from "../components/Icon";
import { Button, PageHeader, StateMessage } from "../components/ui";
import { useAppLibrary } from "../hooks/useAppLibrary";
import { useAppShortcuts } from "../hooks/useAppShortcuts";
import type { AvailableApp } from "../lib/platformApi";
import { addAppShortcut, removeAppShortcut, updateAppShortcutOrder } from "../lib/platformApi";

export function AppsPage() {
  const location = useLocation();
  const navigate = useNavigate();
  const appLibrary = useAppLibrary(true);
  const appShortcuts = useAppShortcuts(true);
  const [shortcutApps, setShortcutApps] = useState<AvailableApp[]>([]);
  const [searchTerm, setSearchTerm] = useState("");
  const [pendingShortcutAppId, setPendingShortcutAppId] = useState<string>();
  const [actionErrorMessage, setActionErrorMessage] = useState("");
  const shortcutAppIds = useMemo(() => new Set(shortcutApps.map((app) => app.id)), [shortcutApps]);

  useEffect(() => {
    setShortcutApps(appShortcuts.apps);
  }, [appShortcuts.apps]);

  useEffect(() => {
    if (location.hash !== "#app-library") {
      return;
    }

    window.requestAnimationFrame(() => {
      document.getElementById("app-library")?.scrollIntoView({ block: "start" });
    });
  }, [appLibrary.apps.length, location.hash]);

  const openApp = (app: AvailableApp) => {
    navigate(app.launchRoute);
  };

  const filteredLibraryApps = useMemo(() => {
    const normalizedSearchTerm = searchTerm.trim().toLowerCase();
    if (!normalizedSearchTerm) {
      return appLibrary.apps;
    }

    return appLibrary.apps.filter((app) =>
      `${app.name} ${app.description} ${app.category}`.toLowerCase().includes(normalizedSearchTerm)
    );
  }, [appLibrary.apps, searchTerm]);

  const handleAddShortcut = async (app: AvailableApp) => {
    if (shortcutAppIds.has(app.id)) {
      return;
    }

    setPendingShortcutAppId(app.id);
    setActionErrorMessage("");
    try {
      await addAppShortcut(app.id);
      appShortcuts.refresh();
    } catch (error) {
      setActionErrorMessage(error instanceof Error ? error.message : "Unable to add app shortcut.");
    } finally {
      setPendingShortcutAppId(undefined);
    }
  };

  const handleRemoveShortcut = async (appId: string) => {
    const previousApps = shortcutApps;
    setShortcutApps((apps) => apps.filter((app) => app.id !== appId));
    setActionErrorMessage("");

    try {
      await removeAppShortcut(appId);
      appShortcuts.refresh();
    } catch (error) {
      setShortcutApps(previousApps);
      setActionErrorMessage(error instanceof Error ? error.message : "Unable to remove app shortcut.");
    }
  };

  const handleReorderShortcuts = (draggedAppId: string, targetAppId?: string) => {
    setShortcutApps((apps) => {
      if (draggedAppId === targetAppId) {
        return apps;
      }

      const draggedIndex = apps.findIndex((app) => app.id === draggedAppId);
      if (draggedIndex < 0) {
        return apps;
      }

      const nextApps = [...apps];
      const [dragged] = nextApps.splice(draggedIndex, 1);
      const targetIndex = targetAppId ? nextApps.findIndex((app) => app.id === targetAppId) : -1;

      if (targetIndex < 0) {
        nextApps.push(dragged);
      } else {
        nextApps.splice(targetIndex, 0, dragged);
      }

      void updateAppShortcutOrder(nextApps.map((app) => app.id))
        .then(() => {
          appShortcuts.refresh();
          setActionErrorMessage("");
        })
        .catch((error) => {
          setActionErrorMessage(error instanceof Error ? error.message : "Unable to save shortcut order.");
          appShortcuts.refresh();
        });

      return nextApps;
    });
  };

  return (
    <main className="saas-page apps-polish-page">
      <PageHeader
        title="Apps"
        description="Your personal App Library. Choose the App Shortcuts that appear on Home and in the top app bar."
        actions={
          <Button variant="primary" onClick={() => navigate("/marketplace")}>
            <Icon name="plus" size={16} />
            Open Marketplace
          </Button>
        }
      />

      {appLibrary.errorMessage ? (
        <StateMessage
          action={
            <Button size="sm" variant="ghost" onClick={appLibrary.refresh}>
              Retry
            </Button>
          }
          variant="error"
        >
          {appLibrary.errorMessage}
        </StateMessage>
      ) : null}

      {appShortcuts.errorMessage ? (
        <StateMessage
          action={
            <Button size="sm" variant="ghost" onClick={appShortcuts.refresh}>
              Retry
            </Button>
          }
          variant="error"
        >
          {appShortcuts.errorMessage}
        </StateMessage>
      ) : null}

      {actionErrorMessage ? (
        <StateMessage variant="error">
          {actionErrorMessage}
        </StateMessage>
      ) : null}

      <section className="app-library-workbench" aria-label="App Library and App Shortcuts">
        <AppLauncherPreview
          apps={shortcutApps}
          onOpen={openApp}
          onRemove={(appId) => void handleRemoveShortcut(appId)}
          onReorder={handleReorderShortcuts}
        />

        <AppLibrarySection
          apps={filteredLibraryApps}
          emptyAction={
            <Button variant="primary" onClick={() => navigate("/marketplace")}>
              <Icon name="plus" size={16} />
              Browse Marketplace
            </Button>
          }
          isLoading={appLibrary.isLoading && appLibrary.apps.length === 0}
          onAddShortcut={(app) => void handleAddShortcut(app)}
          onOpen={openApp}
          pendingShortcutAppId={pendingShortcutAppId}
          searchTerm={searchTerm}
          shortcutAppIds={shortcutAppIds}
          onSearchChange={setSearchTerm}
        />
      </section>
    </main>
  );
}
