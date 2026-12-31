import { useRouter } from "expo-router";
import { useState } from "react";
import { Card } from "../../components/Card";
import { EmptyState } from "../../components/EmptyState";
import { Loadable } from "../../components/Loadable";
import { Screen } from "../../components/Screen";
import { Segmented } from "../../components/Segmented";
import { useTheme } from "../../components/ThemeContext";
import { AppointmentSummary } from "../../features/appointments/AppointmentSummary";
import { stripeOf } from "../../features/appointments/appointmentTone";
import { byTime, isUpcoming } from "../../features/appointments/isUpcoming";
import { useAppointments } from "../../features/appointments/useAppointments";
import { useLanguage } from "../../i18n/LanguageContext";

export default function Bookings() {
  const router = useRouter();
  const { t } = useLanguage();
  const { colors } = useTheme();
  const appointments = useAppointments();
  const [view, setView] = useState<"upcoming" | "past">("upcoming");
  const nothing =
    view === "upcoming"
      ? { icon: "calendar-plus" as const, message: t.noUpcomingBookings,
          action: { title: t.findDoctor, onPress: () => router.navigate("/explore") } }
      : { icon: "history" as const, message: t.noPastVisits };
  return (
    <Screen onRefresh={appointments.reload} refreshing={appointments.loading}>
      <Segmented
        selected={view}
        onSelect={setView}
        options={[
          { value: "upcoming", label: t.upcoming },
          { value: "past", label: t.pastVisits },
        ]}
      />
      <Loadable load={appointments} empty={nothing}>
        {(list) => {
          const shown = list.filter((appointment) => isUpcoming(appointment) === (view === "upcoming")).sort(byTime);
          if (view === "past") shown.reverse(); // the latest visit first
          return (
            <>
              {shown.length === 0 && <EmptyState {...nothing} />}
              {shown.map((appointment, index) => (
                <Card
                  key={`${view}-${appointment.id}`}
                  order={index}
                  stripe={stripeOf(appointment.status, colors)}
                  onPress={() => router.push({ pathname: "/appointment/[id]", params: { id: appointment.id } })}
                >
                  <AppointmentSummary appointment={appointment} />
                </Card>
              ))}
            </>
          );
        }}
      </Loadable>
    </Screen>
  );
}
