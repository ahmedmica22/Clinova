import { useLocalSearchParams } from "expo-router";
import { AppointmentStatus, BookingType, type Appointment } from "../../api/types";
import { Card } from "../../components/Card";
import { Loadable } from "../../components/Loadable";
import { Screen } from "../../components/Screen";
import { Text } from "../../components/Text";
import { AppointmentChanges } from "../../features/appointments/AppointmentChanges";
import { AppointmentSummary } from "../../features/appointments/AppointmentSummary";
import { DemoPayment } from "../../features/appointments/DemoPayment";
import { QueuePlace } from "../../features/appointments/QueuePlace";
import { ReviewForm } from "../../features/appointments/ReviewForm";
import { useAppointments } from "../../features/appointments/useAppointments";
import { useLanguage } from "../../i18n/LanguageContext";

export default function AppointmentDetails() {
  const { id } = useLocalSearchParams<{ id: string }>();
  const { t } = useLanguage();
  const appointments = useAppointments();
  return (
    <Screen onRefresh={appointments.reload} refreshing={appointments.loading}>
      <Loadable load={appointments}>
        {(list) => {
          const appointment = list.find((item) => item.id === Number(id));
          return appointment ? (
            <Details appointment={appointment} onChanged={appointments.reload} />
          ) : (
            <Text variant="muted">{t.notFound}</Text>
          );
        }}
      </Loadable>
    </Screen>
  );
}

function Details({ appointment, onChanged }: { appointment: Appointment; onChanged: () => void }) {
  const { t } = useLanguage();
  const { status, isPaid, isReviewed } = appointment;
  const inQueue =
    appointment.bookingType === BookingType.Queue &&
    (status === AppointmentStatus.Confirmed || status === AppointmentStatus.CheckedIn);
  const payable = !isPaid && status !== AppointmentStatus.Cancelled && status !== AppointmentStatus.NoShow;
  return (
    <>
      <Card>
        <AppointmentSummary appointment={appointment} />
      </Card>
      {inQueue && <QueuePlace appointment={appointment} onChanged={onChanged} />}
      {payable && <DemoPayment appointmentId={appointment.id} onPaid={onChanged} />}
      {status === AppointmentStatus.Completed &&
        (isReviewed ? <Text variant="muted">{t.reviewed}</Text> : <ReviewForm appointmentId={appointment.id} onSent={onChanged} />)}
      <AppointmentChanges appointment={appointment} onChanged={onChanged} />
    </>
  );
}
