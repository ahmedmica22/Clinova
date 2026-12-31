import { useRouter } from "expo-router";
import { MaterialCommunityIcons } from "@expo/vector-icons";
import { StyleSheet, View } from "react-native";
import { doctorPhoto } from "../../api/config";
import type { Appointment } from "../../api/types";
import { Avatar } from "../../components/Avatar";
import { Bubble } from "../../components/Bubble";
import { Button } from "../../components/Button";
import { Card } from "../../components/Card";
import { Pill } from "../../components/Pill";
import { Text } from "../../components/Text";
import { radius, spacing } from "../../components/theme";
import type { ThemeColors } from "../../components/theme";
import { useTheme, useThemeStyles } from "../../components/ThemeContext";
import { friendlyDay, time } from "../../format";
import { useLanguage } from "../../i18n/LanguageContext";

// The next visit, or an invitation to book one.
export function UpcomingHero({ appointment }: { appointment?: Appointment }) {
  const { colors } = useTheme();
  const styles = useThemeStyles(makeStyles);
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
          <View style={styles.doctor}>
            <View style={styles.ring}>
              <Avatar name={appointment.doctor} size={56} round photo={doctorPhoto(appointment.doctorId)} />
            </View>
            <View style={styles.name}>
              <Text variant="title" style={[styles.strong, styles.doctorName]}>
                {appointment.doctor}
              </Text>
              <Text style={styles.soft}>{appointment.clinic}</Text>
            </View>
          </View>
          <View style={styles.when}>
            <MaterialCommunityIcons name="clock-outline" size={18} color={colors.onPrimary} />
            <Text style={[styles.strong, styles.whenText]}>
              {`${friendlyDay(appointment.date, language, t)} · ${time(appointment.start, language)}`}
            </Text>
          </View>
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
          <Button title={t.findDoctor} icon="magnify" variant="light" onPress={() => router.navigate("/explore")} />
        </>
      )}
    </Card>
  );
}

const makeStyles = (colors: ThemeColors) => StyleSheet.create({
  header: { flexDirection: "row", justifyContent: "space-between", alignItems: "center", gap: spacing.small },
  doctor: { flexDirection: "row", alignItems: "center", gap: spacing.medium },
  ring: { padding: 3, borderRadius: radius.pill, backgroundColor: "rgba(255,255,255,0.3)" },
  name: { flex: 1 },
  doctorName: { fontSize: 20, lineHeight: 28 },
  strong: { color: colors.onPrimary },
  soft: { color: "rgba(255,255,255,0.85)" },
  when: {
    flexDirection: "row",
    alignItems: "center",
    gap: spacing.small,
    padding: spacing.medium,
    borderRadius: radius.medium,
    backgroundColor: "rgba(255,255,255,0.14)",
  },
  whenText: { fontWeight: "700" },
});
