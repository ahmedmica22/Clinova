import { useState } from "react";
import { useErrorText } from "../i18n/useErrorText";

export interface ActionOutcome {
  text: string;
  failed: boolean;
}

// Runs one change at a time and keeps its outcome to show next to the button.
export function useAction() {
  const errorText = useErrorText();
  const [busy, setBusy] = useState(false);
  const [message, setMessage] = useState<ActionOutcome | null>(null);

  async function run(action: () => Promise<unknown>, success?: string) {
    setBusy(true);
    setMessage(null);
    try {
      await action();
      if (success) setMessage({ text: success, failed: false });
      return true;
    } catch (error) {
      setMessage({ text: errorText(error), failed: true });
      return false;
    } finally {
      setBusy(false);
    }
  }

  return { busy, message, run };
}
