import { LiveTopic, type Appointment } from "../../api/types";
import { useLoad } from "../../components/useLoad";
import { useSession } from "../session/SessionContext";

export function useAppointments() {
  const { api } = useSession();
  return useLoad("appointments", () => api.get<Appointment[]>("/api/patient/appointments"), [
    LiveTopic.Appointment,
    LiveTopic.Payment,
  ]);
}
