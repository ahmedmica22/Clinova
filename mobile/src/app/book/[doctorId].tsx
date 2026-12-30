import { useLocalSearchParams, useRouter } from "expo-router";
import { useState } from "react";
import { useIdempotencyKeys } from "../../api/useIdempotencyKeys";
import { LiveTopic, type Session } from "../../api/types";
import { ActionMessage } from "../../components/ActionMessage";
import { Chips } from "../../components/Chips";
import { Loadable } from "../../components/Loadable";
import { Screen } from "../../components/Screen";
import { Text } from "../../components/Text";
import { useAction } from "../../components/useAction";
import { useLoad } from "../../components/useLoad";
import { DoctorReviews } from "../../features/booking/DoctorReviews";
import { SessionCard } from "../../features/booking/SessionCard";
import { useSession } from "../../features/session/SessionContext";
import { nextDays } from "../../format";
import { useLanguage } from "../../i18n/LanguageContext";

// Used for new bookings, and with `reschedule` or `followUp` set to an appointment id.
export default function Book() {
  const params = useLocalSearchParams<{ doctorId: string; name: string; reschedule?: string; followUp?: string }>();
  const { api } = useSession();
  const { t } = useLanguage();
  const router = useRouter();
  const action = useAction();
  const keys = useIdempotencyKeys();
  const days = nextDays(14);
  const [date, setDate] = useState(days[0]);
  const sessions = useLoad(
    `${params.doctorId}-${date}`,
    () => api.get<Session[]>(`/api/availability/${params.doctorId}?date=${date}`),
    [LiveTopic.Availability, LiveTopic.Appointment],
  );

  const path = params.reschedule
    ? `/api/patient/bookings/${params.reschedule}/reschedule`
    : params.followUp
      ? `/api/patient/bookings/${params.followUp}/follow-up`
      : "/api/patient/bookings";

  async function book(workingSessionId: number, slotId: number | null) {
    const choice = `${workingSessionId}-${slotId}`;
    const done = await action.run(async () => {
      await api.post(path, { workingSessionId, slotId, idempotencyKey: keys.keyFor(choice) });
      keys.finished(choice);
    }, t.booked);
    if (done) {
      router.dismissAll();
      router.navigate("/appointments");
    } else sessions.reload();
  }

  return (
    <Screen onRefresh={sessions.reload} refreshing={sessions.loading}>
      <Text variant="title">{params.name}</Text>
      <Chips selected={date} onSelect={setDate} options={days.map((value) => ({ value, label: value.slice(5) }))} />
      <ActionMessage message={action.message} />
      <Loadable load={sessions}>
        {(list) => (
          <>
            {list.map((session) => (
              <SessionCard key={session.id} session={session} busy={action.busy} onChoose={(slotId) => book(session.id, slotId)} />
            ))}
          </>
        )}
      </Loadable>
      {!params.reschedule && !params.followUp && <DoctorReviews doctorId={params.doctorId} />}
    </Screen>
  );
}
