import { useLocalSearchParams, useRouter } from "expo-router";
import { useState } from "react";
import { useIdempotencyKeys } from "../../api/useIdempotencyKeys";
import { LiveTopic, type Doctor, type Session } from "../../api/types";
import { ActionMessage } from "../../components/ActionMessage";
import { Loadable } from "../../components/Loadable";
import { Screen } from "../../components/Screen";
import { Text } from "../../components/Text";
import { useAction } from "../../components/useAction";
import { useLoad } from "../../components/useLoad";
import { BookingConfirmed } from "../../features/booking/BookingConfirmed";
import { DayStrip } from "../../features/booking/DayStrip";
import { DoctorProfile } from "../../features/booking/DoctorProfile";
import { DoctorReviews } from "../../features/booking/DoctorReviews";
import { SessionCard } from "../../features/booking/SessionCard";
import { useSession } from "../../features/session/SessionContext";
import { nextDays } from "../../format";
import { useLanguage } from "../../i18n/LanguageContext";

// Used for new bookings, and with `reschedule` or `followUp` set to an appointment id.
export default function Book() {
  const params = useLocalSearchParams<{
    doctorId: string;
    name: string;
    profile?: string;
    reschedule?: string;
    followUp?: string;
  }>();
  const { api } = useSession();
  const { t } = useLanguage();
  const router = useRouter();
  const action = useAction();
  const keys = useIdempotencyKeys();
  const days = nextDays(14);
  const [date, setDate] = useState(days[0]);
  const [booked, setBooked] = useState<{ date: string; start: string } | null>(null);
  const sessions = useLoad(
    `${params.doctorId}-${date}`,
    () => api.get<Session[]>(`/api/availability/${params.doctorId}?date=${date}`),
    [LiveTopic.Availability, LiveTopic.Appointment],
  );
  const doctor = params.profile ? (JSON.parse(params.profile) as Doctor) : null;

  const path = params.reschedule
    ? `/api/patient/bookings/${params.reschedule}/reschedule`
    : params.followUp
      ? `/api/patient/bookings/${params.followUp}/follow-up`
      : "/api/patient/bookings";

  async function book(workingSessionId: number, slotId: number | null, start: string) {
    const choice = `${workingSessionId}-${slotId}`;
    const done = await action.run(async () => {
      await api.post(path, { workingSessionId, slotId, idempotencyKey: keys.keyFor(choice) });
      keys.finished(choice);
    });
    if (done) setBooked({ date, start });
    else sessions.reload();
  }

  function showBookings() {
    router.dismissAll();
    router.navigate("/appointments");
  }

  if (booked)
    return (
      <Screen>
        <BookingConfirmed date={booked.date} start={booked.start} onDone={showBookings} />
      </Screen>
    );

  return (
    <Screen onRefresh={sessions.reload} refreshing={sessions.loading}>
      {doctor ? <DoctorProfile doctor={doctor} /> : <Text variant="heading">{params.name}</Text>}
      <Text variant="title">{t.selectSession}</Text>
      <DayStrip days={days} selected={date} onSelect={setDate} />
      <ActionMessage message={action.message} />
      <Loadable load={sessions}>
        {(list) => (
          <>
            {list.map((session, index) => (
              <SessionCard
                key={session.id}
                session={session}
                order={index}
                busy={action.busy}
                onChoose={(slotId, start) => book(session.id, slotId, start)}
              />
            ))}
          </>
        )}
      </Loadable>
      {!params.reschedule && !params.followUp && <DoctorReviews doctorId={params.doctorId} />}
    </Screen>
  );
}
