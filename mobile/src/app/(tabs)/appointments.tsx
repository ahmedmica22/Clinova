import { useRouter } from "expo-router";
import { Card } from "../../components/Card";
import { Loadable } from "../../components/Loadable";
import { Screen } from "../../components/Screen";
import { AppointmentSummary } from "../../features/appointments/AppointmentSummary";
import { useAppointments } from "../../features/appointments/useAppointments";

export default function Appointments() {
  const router = useRouter();
  const appointments = useAppointments();
  return (
    <Screen onRefresh={appointments.reload} refreshing={appointments.loading}>
      <Loadable load={appointments}>
        {(list) => (
          <>
            {list.map((appointment) => (
              <Card
                key={appointment.id}
                onPress={() => router.push({ pathname: "/appointment/[id]", params: { id: appointment.id } })}
              >
                <AppointmentSummary appointment={appointment} />
              </Card>
            ))}
          </>
        )}
      </Loadable>
    </Screen>
  );
}
