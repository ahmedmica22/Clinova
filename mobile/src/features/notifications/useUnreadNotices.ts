import type { NotificationPage } from "../../api/types";
import { useLoad } from "../../components/useLoad";
import { useSession } from "../session/SessionContext";

// The first page of notifications also carries how many are unread, for the badges.
export function useUnreadNotices() {
  const { api } = useSession();
  return useLoad("unread", () => api.get<NotificationPage>("/api/patient/notifications"));
}
