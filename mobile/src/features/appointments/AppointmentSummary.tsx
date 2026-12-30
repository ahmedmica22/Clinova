import { AppointmentStatus, BookingType, type Appointment } from "../../api/types";
import { Text } from "../../components/Text";
import { day, time } from "../../format";
import { useLanguage } from "../../i18n/LanguageContext";

export function AppointmentSummary({ appointment }: { appointment: Appointment }) {
  const { t } = useLanguage();
  const cancelled = appointment.status === AppointmentStatus.Cancelled;
  return (
    <>
      <Text variant="title">{appointment.doctor}</Text>
      <Text>{`${day(appointment.date)} · ${time(appointment.start)} · ${appointment.clinic}`}</Text>
      {appointment.bookingType === BookingType.Queue && <Text>{`${t.queueNumber}: ${appointment.queueNumber}`}</Text>}
      <Text variant={cancelled ? "error" : "success"}>{t.statuses[appointment.status]}</Text>
      <Text variant="muted">{`${t.fee}: ${appointment.fee} ${t.currency} · ${appointment.isPaid ? t.paid : t.unpaid}`}</Text>
    </>
  );
}
