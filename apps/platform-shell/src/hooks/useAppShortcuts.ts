import { useCallback, useEffect, useState } from "react";
import { getAppShortcuts, type AvailableApp } from "../lib/platformApi";

type AppShortcutsState = {
  apps: AvailableApp[];
  isLoading: boolean;
  errorMessage: string;
  refresh: () => void;
};

export function useAppShortcuts(isEnabled: boolean): AppShortcutsState {
  const [apps, setApps] = useState<AvailableApp[]>([]);
  const [isLoading, setIsLoading] = useState(false);
  const [errorMessage, setErrorMessage] = useState("");
  const [refreshKey, setRefreshKey] = useState(0);

  const refresh = useCallback(() => {
    setRefreshKey((currentKey) => currentKey + 1);
  }, []);

  useEffect(() => {
    if (!isEnabled) {
      return;
    }

    const abortController = new AbortController();
    setIsLoading(true);
    setErrorMessage("");

    getAppShortcuts(abortController.signal)
      .then(setApps)
      .catch((error: unknown) => {
        if (!abortController.signal.aborted) {
          setErrorMessage(error instanceof Error ? error.message : "Unable to load your app shortcuts.");
        }
      })
      .finally(() => {
        if (!abortController.signal.aborted) {
          setIsLoading(false);
        }
      });

    return () => abortController.abort();
  }, [isEnabled, refreshKey]);

  return { apps, isLoading, errorMessage, refresh };
}
