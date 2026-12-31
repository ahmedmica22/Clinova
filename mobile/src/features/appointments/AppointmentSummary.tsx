import { StyleSheet, View } from "react-native";
import { doctorPhoto } from "../../api/config";
import { BookingType, type Appointment } from "../../api/types";
import { Avatar } from "../../components/Avatar";
import { Fact, Facts } from "../../components/Fact";
import { Pill } from "../../components/Pill";
import { Text } from "../../components/Text";
import { spacing } from "../../components/theme";
import { localDate, time } from "../../format";
import { useLanguage } from "../../i18n/LanguageContext";
import { toneOf } from "./appointmentTone";

export function AppointmentSummary({ appointment }: { appointment: Appointment }) {
  const { t, language } = useLanguage();
  return (
    <>
      <View style={styles.header}>
        <Avatar name={appointment.doctor} size={52} round photo={doctorPhoto(appointment.doctorId)} />
        <View style={styles.name}>
          <Text variant="title">{appointment.doctor}</Text>
          <Text variant="muted">{appointment.clinic}</Text>
        </View>
        <Pill label={t.statuses[appointment.status]} tone={toneOf(appointment.status)} />
      </View>
      <Facts>
        <Fact icon="calendar-blank-outline" label={t.date}
          value={localDate(appointment.date, language, { weekday: "short", day: "numeric", month: "long" })} />
        <Fact icon="clock-outline" label={t.timeLabel} value={time(appointment.start, language)} />
        {appointment.bookingType === BookingType.Queue && (
          <Fact icon="account-clock-outline" label={t.queueNumber} value={String(appointment.queueNumber ?? "")} />
        )}
        <Fact icon="cash" label={t.fee}
          value={`${appointment.fee} ${t.currency} · ${appointment.isPaid ? t.paid : t.unpaid}`} />
      </Facts>
    </>
  );
}

const styles = StyleSheet.create({
  header: { flexDirection: "row", alignItems: "center", gap: spacing.medium },
  name: { flex: 1 },
});
