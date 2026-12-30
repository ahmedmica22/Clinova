import { useRouter } from "expo-router";
import { StyleSheet, View } from "react-native";
import type { Appointment } from "../../api/types";
import { Bubble } from "../../components/Bubble";
import { Button } from "../../components/Button";
import { Card } from "../../components/Card";
import { Pill } from "../../components/Pill";
import { Text } from "../../components/Text";
import { colors, spacing } from "../../components/theme";
import { friendlyDay, time } from "../../format";
import { useLanguage } from "../../i18n/LanguageContext";

// The next visit, or an invitation to book one.
export function UpcomingHero({ appointment }: { appointment?: Appointment }) {
  const { t, language } = useLanguage();
  const router = useRouter();
  return (
    <Card tone="primary" order={1}>
      <Bubble size={170} color="rgba(255,255,255,0.10)" position={{ top: -60, end: -40 }} />
      <Bubble size={70} color="rgba(255,255,255,0.08)" position={{ bottom: -10, end: 70 }} duration={2900} />
      {appointment ? (
        <>
          <View style={styles.header}>
            <Text style={styles.soft}>{t.upcomingAppointment}</Text>
            <Pill label={t.statuses[appointment.status]} tone="light" />
          </View>
          <Text variant="heading" style={styles.strong}>
            {appointment.doctor}
          </Text>
          <Text style={styles.soft}>{appointment.clinic}</Text>
          <Text style={[styles.strong, styles.when]}>
            {`${friendlyDay(appointment.date, language, t)} · ${time(appointment.start)}`}
          </Text>
          <Button
            title={t.viewDetails}
            variant="light"
            onPress={() => router.push({ pathname: "/appointment/[id]", params: { id: appointment.id } })}
          />
        </>
      ) : (
        <>
          <Text variant="heading" style={styles.strong}>
            {t.bookConfidence}
          </Text>
          <Text style={styles.soft}>{t.careFits}</Text>
          <Button title={t.findDoctor} variant="light" onPress={() => router.navigate("/explore")} />
        </>
      )}
    </Card>
  );
}

const styles = StyleSheet.create({
  header: { flexDirection: "row", justifyContent: "space-between", alignItems: "center", gap: spacing.small },
  strong: { color: colors.surface },
  soft: { color: "rgba(255,255,255,0.85)" },
  when: { fontWeight: "700", marginBottom: spacing.small },
});
