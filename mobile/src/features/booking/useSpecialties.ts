import type { Option } from "../../api/types";
import { useLoad } from "../../components/useLoad";
import { useSession } from "../session/SessionContext";

export function useSpecialties() {
  const { api } = useSession();
  return useLoad("specialties", () => api.get<Option[]>("/api/catalog/specialties"));
}
