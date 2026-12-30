import { useRouter } from "expo-router";
import { useState } from "react";
import { Card } from "../../components/Card";
import { EmptyState } from "../../components/EmptyState";
import { Chips } from "../../components/Chips";
import { Loadable } from "../../components/Loadable";
import { Screen } from "../../components/Screen";
import { Text } from "../../components/Text";
import { AppointmentSummary } from "../../features/appointments/AppointmentSummary";
import { byTime, isUpcoming } from "../../features/appointments/isUpcoming";
import { useAppointments } from "../../features/appointments/useAppointments";
import { useLanguage } from "../../i18n/LanguageContext";

export default function Bookings() {
  const router = useRouter();
  const { t } = useLanguage();
  const appointments = useAppointments();
  const [view, setView] = useState<"upcoming" | "past">("upcoming");
  return (
    <Screen onRefresh={appointments.reload} refreshing={appointments.loading}>
      <Chips
        stretch
        selected={view}
        onSelect={setView}
        options={[
          { value: "upcoming", label: t.upcoming },
          { value: "past", label: t.pastVisits },
        ]}
      />
      <Loadable load={appointments}>
        {(list) => {
          const shown = list.filter((appointment) => isUpcoming(appointment) === (view === "upcoming")).sort(byTime);
          if (view === "past") shown.reverse(); // the latest visit first
          return (
            <>
              {shown.length === 0 && <EmptyState />}
              {shown.map((appointment, index) => (
                <Card
                  key={appointment.id}
                  order={index}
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
