import { useRef } from "react";

// Retrying the same action reuses its key, so the server does it only once.
export function useIdempotencyKeys() {
  const keys = useRef(new Map<string, string>());
  return {
    keyFor(action: string) {
      let key = keys.current.get(action);
      if (!key) {
        key = `${Date.now().toString(36)}-${Math.random().toString(36).slice(2)}`;
        keys.current.set(action, key);
      }
      return key;
    },
    // Call after the server has answered; the next attempt is a new action.
    finished: (action: string) => void keys.current.delete(action),
  };
}
