import { ApiError } from "../api/ApiError";
import { useLanguage } from "./LanguageContext";

// The server explains refused actions; the rest is described by the status.
export function useErrorText() {
  const { t } = useLanguage();
  return (error: unknown) => {
    if (!(error instanceof ApiError)) return t.failed;
    if (error.status === 0) return t.offline;
    if (error.message) return error.message;
    if (error.status === 403) return t.forbidden;
    if (error.status === 404) return t.notFound;
    if (error.status === 429) return t.tooMany;
    return t.failed;
  };
}
