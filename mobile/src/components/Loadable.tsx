import type { ReactNode } from "react";
import { useErrorText } from "../i18n/useErrorText";
import { useLanguage } from "../i18n/LanguageContext";
import { Button } from "./Button";
import { EmptyState } from "./EmptyState";
import { Skeleton } from "./Skeleton";
import { Text } from "./Text";
import type { Load } from "./useLoad";

// Loading, error and empty states in one place; children render the loaded data.
export function Loadable<T>({ load, children }: { load: Load<T>; children: (data: T) => ReactNode }) {
  const { t } = useLanguage();
  const errorText = useErrorText();
  if (load.error)
    return (
      <>
        <Text variant="error">{errorText(load.error)}</Text>
        <Button title={t.retry} variant="outlined" onPress={load.reload} />
      </>
    );
  if (load.data === undefined) return <Skeleton label={t.loading} />;
  if (Array.isArray(load.data) && load.data.length === 0) return <EmptyState />;
  return <>{children(load.data)}</>;
}
