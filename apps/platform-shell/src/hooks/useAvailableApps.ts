import { useCallback, useEffect, useState } from "react";
import { getAvailableApps, type AvailableApp } from "../lib/platformApi";

type AvailableAppsState = {
  apps: AvailableApp[];
  isLoading: boolean;
  errorMessage: string;
  refresh: () => void;
};

export function useAvailableApps(isEnabled: boolean): AvailableAppsState {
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

    getAvailableApps(abortController.signal)
      .then((availableApps) => {
        setApps(availableApps);
      })
      .catch((error: unknown) => {
        if (!abortController.signal.aborted) {
          setErrorMessage(error instanceof Error ? error.message : "Unable to load apps.");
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
