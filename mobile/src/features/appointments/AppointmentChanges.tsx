import { useRouter } from "expo-router";
import { Alert } from "react-native";
import { AppointmentStatus, AppointmentType, BookingType, type Appointment } from "../../api/types";
import { ActionMessage } from "../../components/ActionMessage";
import { Button } from "../../components/Button";
import { useAction } from "../../components/useAction";
import { useLanguage } from "../../i18n/LanguageContext";
import { useSession } from "../session/SessionContext";

// Offers only what can apply to the status; the server makes the final decision.
export function AppointmentChanges({ appointment, onChanged }: { appointment: Appointment; onChanged: () => void }) {
  const { api } = useSession();
  const { t } = useLanguage();
  const router = useRouter();
  const action = useAction();
  const { id, status, doctorId, doctor, type, bookingType } = appointment;
  const waiting = status === AppointmentStatus.Confirmed || status === AppointmentStatus.CheckedIn;
  const canReschedule = waiting && !(bookingType === BookingType.Queue && status === AppointmentStatus.CheckedIn);
  const canFollowUp = status === AppointmentStatus.Completed && type === AppointmentType.NewConsultation;

  const book = (extra: { reschedule: number } | { followUp: number }) =>
    router.push({ pathname: "/book/[doctorId]", params: { doctorId, name: doctor, ...extra } });

  const confirmCancel = () =>
    Alert.alert(t.cancel, t.cancelQuestion, [
      { text: t.no, style: "cancel" },
      {
        text: t.yes,
        style: "destructive",
        onPress: async () => {
          if (await action.run(() => api.post(`/api/patient/bookings/${id}/cancel`, {}))) onChanged();
        },
      },
    ]);

  return (
    <>
      {canReschedule && <Button title={t.reschedule} icon="calendar-sync-outline" variant="outlined" onPress={() => book({ reschedule: id })} />}
      {canFollowUp && <Button title={t.followUp} icon="calendar-plus" onPress={() => book({ followUp: id })} />}
      {waiting && <Button title={t.cancel} icon="close-circle-outline" variant="danger" busy={action.busy} onPress={confirmCancel} />}
      <ActionMessage message={action.message} />
    </>
  );
}
