import { useLocalSearchParams } from "expo-router";
import { AppointmentStatus, BookingType, type Appointment } from "../../api/types";
import { Card } from "../../components/Card";
import { EmptyState } from "../../components/EmptyState";
import { Loadable } from "../../components/Loadable";
import { Screen } from "../../components/Screen";
import { useTheme } from "../../components/ThemeContext";
import { Pill } from "../../components/Pill";
import { AppointmentChanges } from "../../features/appointments/AppointmentChanges";
import { AppointmentSummary } from "../../features/appointments/AppointmentSummary";
import { stripeOf } from "../../features/appointments/appointmentTone";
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
            <EmptyState icon="calendar-question" message={t.notFound} />
          );
        }}
      </Loadable>
    </Screen>
  );
}

function Details({ appointment, onChanged }: { appointment: Appointment; onChanged: () => void }) {
  const { t } = useLanguage();
  const { colors } = useTheme();
  const { status, isPaid, isReviewed } = appointment;
  const inQueue =
    appointment.bookingType === BookingType.Queue &&
    (status === AppointmentStatus.Confirmed || status === AppointmentStatus.CheckedIn);
  const payable = !isPaid && status !== AppointmentStatus.Cancelled && status !== AppointmentStatus.NoShow;
  return (
    <>
      <Card stripe={stripeOf(status, colors)}>
        <AppointmentSummary appointment={appointment} />
      </Card>
      {inQueue && <QueuePlace appointment={appointment} onChanged={onChanged} />}
      {payable && <DemoPayment appointmentId={appointment.id} onPaid={onChanged} />}
      {status === AppointmentStatus.Completed &&
        (isReviewed ? <Pill label={t.reviewed} tone="success" /> : <ReviewForm appointmentId={appointment.id} onSent={onChanged} />)}
      <AppointmentChanges appointment={appointment} onChanged={onChanged} />
    </>
  );
}
