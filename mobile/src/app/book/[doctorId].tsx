import { useLocalSearchParams, useRouter } from "expo-router";
import { useState } from "react";
import { useIdempotencyKeys } from "../../api/useIdempotencyKeys";
import { BookingType, type Doctor, type Session } from "../../api/types";
import { ActionMessage } from "../../components/ActionMessage";
import { Loadable } from "../../components/Loadable";
import { FadeIn } from "../../components/motion";
import { Screen } from "../../components/Screen";
import { Text } from "../../components/Text";
import { useAction } from "../../components/useAction";
import { useLoad } from "../../components/useLoad";
import { BookingConfirmed } from "../../features/booking/BookingConfirmed";
import { DayColumns } from "../../features/booking/DayColumns";
import { DoctorAbout } from "../../features/booking/DoctorAbout";
import { DoctorProfile } from "../../features/booking/DoctorProfile";
import { DoctorReviews } from "../../features/booking/DoctorReviews";
import { SessionCard } from "../../features/booking/SessionCard";
import { useSession } from "../../features/session/SessionContext";
import { nextDays } from "../../format";
import { useLanguage } from "../../i18n/LanguageContext";

// A queue with places left, or a fixed session with a free time.
const isOpen = (session: Session) =>
  session.type === BookingType.Queue ? (session.capacity ?? 0) > 0 : session.slots.some((slot) => slot.available);

const DAYS_PER_PAGE = 3;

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
  const allDays = nextDays(14);
  const [page, setPage] = useState(0);
  const days = allDays.slice(page * DAYS_PER_PAGE, (page + 1) * DAYS_PER_PAGE);
  const [date, setDate] = useState<string | null>(null);
  const [booked, setBooked] = useState<{ date: string; start: string } | null>(null);
  // The open sessions of the days on screen.
  const sessions = useLoad(`${params.doctorId}-${page}`, async () => {
    const lists = await Promise.all(
      days.map((day) => api.get<Session[]>(`/api/availability/${params.doctorId}?date=${day}`)),
    );
    return lists.map((list) => list.filter(isOpen));
  });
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
    if (done && date) setBooked({ date, start });
    else sessions.reload();
  }

  function turnPage(next: number) {
    setPage(next);
    setDate(null);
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
      <FadeIn order={2}>
        <Text variant="title" style={{ textAlign: "center" }}>{t.chooseAppointment}</Text>
      </FadeIn>
      <ActionMessage message={action.message} />
      <Loadable load={sessions}>
        {(lists) => (
          <>
            <DayColumns
              days={days}
              sessions={lists}
              selected={date}
              onSelect={setDate}
              onPrevious={page > 0 ? () => turnPage(page - 1) : undefined}
              onNext={(page + 1) * DAYS_PER_PAGE < allDays.length ? () => turnPage(page + 1) : undefined}
            />
            {(date ? (lists[days.indexOf(date)] ?? []) : []).map((session, index) => (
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
      {doctor && <DoctorAbout doctor={doctor} />}
      {!params.reschedule && !params.followUp && <DoctorReviews doctorId={params.doctorId} rating={doctor?.rating ?? null} />}
    </Screen>
  );
}
