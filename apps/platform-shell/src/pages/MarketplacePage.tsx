import { useMemo, useState } from "react";
import { useNavigate } from "react-router-dom";
import { MarketplaceAppCard } from "../components/MarketplaceAppCard";
import { Button, PageHeader, SearchField, StateMessage } from "../components/ui";
import { useAvailableApps } from "../hooks/useAvailableApps";
import { addMyApp, removeMyApp, type AvailableApp } from "../lib/platformApi";

type StatusFilter = "all" | "added" | "available";

export function MarketplacePage() {
  const navigate = useNavigate();
  const { apps, isLoading, errorMessage, refresh } = useAvailableApps(true);
  const [searchTerm, setSearchTerm] = useState("");
  const [statusFilter, setStatusFilter] = useState<StatusFilter>("all");
  const [updatingAppId, setUpdatingAppId] = useState<string | null>(null);
  const [actionErrorMessage, setActionErrorMessage] = useState("");

  const filteredApps = useMemo(() => {
    const normalizedSearchTerm = searchTerm.trim().toLowerCase();

    return apps.filter((app) => {
      const matchesSearch =
        !normalizedSearchTerm ||
        `${app.name} ${app.description} ${app.category}`.toLowerCase().includes(normalizedSearchTerm);
      const matchesStatus =
        statusFilter === "all" ||
        (statusFilter === "added" ? app.isAdded : !app.isAdded);

      return matchesSearch && matchesStatus;
    });
  }, [apps, searchTerm, statusFilter]);
  const addedCount = apps.filter((app) => app.isAdded).length;
  const availableCount = apps.length - addedCount;

  const handleToggleLibrary = async (app: AvailableApp) => {
    setUpdatingAppId(app.id);
    setActionErrorMessage("");

    try {
      if (app.isAdded) {
        await removeMyApp(app.id);
      } else {
        await addMyApp(app.id);
      }

      refresh();
    } catch (error: unknown) {
      setActionErrorMessage(error instanceof Error ? error.message : "Unable to update App Library.");
    } finally {
      setUpdatingAppId(null);
    }
  };

  return (
    <main className="saas-page marketplace-polish-page">
      <PageHeader
        title="Operations Module Marketplace"
        description="Add enabled fintech operations modules to your App Library. Modules can be opened after they are added."
        actions={
          <SearchField
            className="marketplace-polish-search"
            label="Search operations modules"
            onChange={setSearchTerm}
            placeholder="Search workflow, documents, compliance..."
            value={searchTerm}
          />
        }
      />

      <div className="reference-market-tabs" role="tablist" aria-label="Marketplace status filters">
        <button className={statusFilter === "all" ? "active" : ""} type="button" onClick={() => setStatusFilter("all")}>
          All Modules <span>{apps.length}</span>
        </button>
        <button className={statusFilter === "available" ? "active" : ""} type="button" onClick={() => setStatusFilter("available")}>
          Available <span>{availableCount}</span>
        </button>
        <button className={statusFilter === "added" ? "active" : ""} type="button" onClick={() => setStatusFilter("added")}>
          Added <span>{addedCount}</span>
        </button>
      </div>

      {errorMessage ? (
        <StateMessage
          action={
            <Button size="sm" variant="ghost" onClick={refresh}>
              Retry
            </Button>
          }
          variant="error"
        >
          {errorMessage}
        </StateMessage>
      ) : null}

      {actionErrorMessage ? (
        <StateMessage variant="error">
          {actionErrorMessage}
        </StateMessage>
      ) : null}

      {isLoading && apps.length === 0 ? (
        <StateMessage title="Loading Marketplace" variant="loading">
          Fetching apps enabled for your business unit.
        </StateMessage>
      ) : null}

      {!isLoading && !errorMessage && filteredApps.length === 0 ? (
        <StateMessage title={apps.length === 0 ? "No apps available" : "No matching apps"} variant="empty">
          {apps.length === 0 ? "No apps are available for your business unit yet." : "No apps match the current filters."}
        </StateMessage>
      ) : null}

      {filteredApps.length > 0 ? (
        <div className="reference-market-grid">
          {filteredApps.map((app) => (
            <MarketplaceAppCard
              app={app}
              isUpdating={updatingAppId === app.id}
              key={app.id}
              onOpen={app.isAdded ? () => navigate(app.launchRoute) : undefined}
              onToggleLibrary={handleToggleLibrary}
            />
          ))}
        </div>
      ) : null}
    </main>
  );
}
