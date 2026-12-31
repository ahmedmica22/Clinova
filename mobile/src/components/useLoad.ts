import { useFocusEffect } from "expo-router";
import { useCallback, useEffect, useRef, useState } from "react";
import { AppState } from "react-native";

export interface Load<T> {
  data: T | undefined;
  error: unknown;
  loading: boolean;
  reload(): void;
}

// Fetches when the screen is shown, when `key` changes and when the app returns to the front.
export function useLoad<T>(key: string, fetch: () => Promise<T>): Load<T> {
  const [state, setState] = useState<{ key: string; data?: T; error?: unknown; loading: boolean }>({
    key,
    loading: true,
  });
  const latest = useRef({ key, fetch, request: 0 });
  latest.current.key = key;
  latest.current.fetch = fetch;

  const reload = useCallback(() => {
    const { key: requested } = latest.current;
    const request = ++latest.current.request;
    setState((previous) => ({ ...previous, loading: true }));
    latest.current.fetch().then(
      // A slower, older answer must not replace a newer one.
      (data) => request === latest.current.request && setState({ key: requested, data, loading: false }),
      (error) => request === latest.current.request && setState({ key: requested, error, loading: false }),
    );
  }, []);

  // Runs on focus, and again when the key changes while the screen is shown.
  useFocusEffect(useCallback(() => reload(), [key, reload]));
  // The tab shown right after signing in can miss its focus event, which would leave it empty.
  useEffect(() => {
    if (latest.current.request === 0) reload();
  }, [reload]);
  useEffect(() => {
    const appState = AppState.addEventListener("change", (state) => {
      if (state === "active") reload();
    });
    return () => appState.remove();
  }, [reload]);

  const current = state.key === key;
  return { data: current ? state.data : undefined, error: current ? state.error : undefined, loading: state.loading, reload };
}
