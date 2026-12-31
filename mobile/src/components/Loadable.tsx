import type { ReactNode } from "react";
import { useErrorText } from "../i18n/useErrorText";
import { useLanguage } from "../i18n/LanguageContext";
import { EmptyState, type EmptyContent } from "./EmptyState";
import { ErrorState } from "./ErrorState";
import { Skeleton } from "./Skeleton";
import type { Load } from "./useLoad";

interface Props<T> {
  load: Load<T>;
  empty?: EmptyContent; // what to say when a list comes back with nothing
  children: (data: T) => ReactNode;
}

// Loading, error and empty states in one place; children render the loaded data.
export function Loadable<T>({ load, empty, children }: Props<T>) {
  const { t } = useLanguage();
  const errorText = useErrorText();
  if (load.error) return <ErrorState message={errorText(load.error)} onRetry={load.reload} />;
  if (load.data === undefined) return <Skeleton label={t.loading} />;
  if (Array.isArray(load.data) && load.data.length === 0) return <EmptyState {...empty} />;
  return <>{children(load.data)}</>;
}
