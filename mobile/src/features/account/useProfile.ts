import type { AccountProfile } from "../../api/types";
import { useLoad } from "../../components/useLoad";
import { useSession } from "../session/SessionContext";

export function useProfile() {
  const { api } = useSession();
  return useLoad("profile", () => api.get<AccountProfile>("/api/patient/account/profile"));
}
