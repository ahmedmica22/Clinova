import { StyleSheet, View } from "react-native";
import { doctorPhoto } from "../../api/config";
import { AppointmentStatus, BookingType, type Appointment } from "../../api/types";
import { Avatar } from "../../components/Avatar";
import { Pill } from "../../components/Pill";
import { Row } from "../../components/Row";
import { Text } from "../../components/Text";
import { spacing } from "../../components/theme";
import { localDate, time } from "../../format";
import { useLanguage } from "../../i18n/LanguageContext";

function toneOf(status: number) {
  if (status === AppointmentStatus.Completed) return "success" as const;
  if (status === AppointmentStatus.Cancelled || status === AppointmentStatus.NoShow) return "danger" as const;
  return "tint" as const;
}

export function AppointmentSummary({ appointment }: { appointment: Appointment }) {
  const { t, language } = useLanguage();
  return (
    <>
      <View style={styles.header}>
        <Avatar name={appointment.doctor} photo={doctorPhoto(appointment.doctorId)} />
        <View style={styles.name}>
          <Text variant="title">{appointment.doctor}</Text>
          <Text variant="muted">{appointment.clinic}</Text>
        </View>
        <Pill label={t.statuses[appointment.status]} tone={toneOf(appointment.status)} />
      </View>
      <Row label={t.date}>{localDate(appointment.date, language, { weekday: "short", day: "numeric", month: "long" })}</Row>
      <Row label={t.timeLabel}>{time(appointment.start, language)}</Row>
      {appointment.bookingType === BookingType.Queue && <Row label={t.queueNumber}>{appointment.queueNumber ?? ""}</Row>}
      <Row label={t.fee}>{`${appointment.fee} ${t.currency} · ${appointment.isPaid ? t.paid : t.unpaid}`}</Row>
    </>
  );
}

const styles = StyleSheet.create({
  header: { flexDirection: "row", alignItems: "center", gap: spacing.medium },
  name: { flex: 1 },
});
