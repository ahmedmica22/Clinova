import { useFocusEffect } from "expo-router";
import { useCallback, useRef, useState } from "react";
import { useLive } from "../features/live/LiveContext";

export interface Load<T> {
  data: T | undefined;
  error: unknown;
  loading: boolean;
  reload(): void;
}

// Fetches when the screen is shown, when `key` changes and when the server reports a change.
export function useLoad<T>(key: string, fetch: () => Promise<T>, topics: readonly number[] = []): Load<T> {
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
  useLive(topics, reload);

  const current = state.key === key;
  return { data: current ? state.data : undefined, error: current ? state.error : undefined, loading: state.loading, reload };
}
