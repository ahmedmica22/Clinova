import { StyleSheet, View } from "react-native";
import type { Doctor } from "../../api/types";
import { Button } from "../../components/Button";
import { IconLine } from "../../components/IconLine";
import { FadeIn, PressScale } from "../../components/motion";
import { Text } from "../../components/Text";
import { radius, shadows, spacing } from "../../components/theme";
import type { ThemeColors } from "../../components/theme";
import { useThemeStyles } from "../../components/ThemeContext";
import { friendlyDay } from "../../format";
import { useLanguage } from "../../i18n/LanguageContext";
import { DoctorPhoto } from "./DoctorPhoto";
import { RatingLine } from "./RatingLine";
import { useOpenDoctor } from "./useOpenDoctor";

export function DoctorCard({ doctor, order }: { doctor: Doctor; order?: number }) {
  const styles = useThemeStyles(makeStyles);
  const { t, language } = useLanguage();
  const open = useOpenDoctor();
  const next = doctor.nextAvailableDate;
  return (
    <FadeIn order={order}>
      <View style={styles.card}>
        <PressScale accessibilityRole="button" onPress={() => open(doctor)}>
          <View style={styles.header}>
            <DoctorPhoto doctor={doctor} size={72} />
            <View style={styles.fill}>
              <Text variant="title" style={styles.name} numberOfLines={1}>{doctor.name}</Text>
              <RatingLine doctor={doctor} />
              <Text variant="muted" numberOfLines={1}>{doctor.specialty}</Text>
            </View>
          </View>
          <View style={styles.facts}>
            <IconLine icon="stethoscope">
              <Text variant="muted" numberOfLines={2}>{doctor.biography || doctor.qualifications}</Text>
            </IconLine>
            <IconLine icon="map-marker-outline">
              <Text variant="muted" numberOfLines={2}>{`${doctor.area} : ${doctor.address}`}</Text>
            </IconLine>
            <IconLine icon="cash">
              <Text variant="muted">{`${t.fees}: ${doctor.consultationFee} ${t.currency}`}</Text>
            </IconLine>
          </View>
        </PressScale>
        <View style={styles.actions}>
          <View style={styles.availability}>
            <Text variant="muted">{next ? `${t.available} ${friendlyDay(next, language, t)}` : t.noUpcoming}</Text>
          </View>
          <View style={styles.book}>
            <Button title={t.book} icon="calendar-plus" disabled={!next} onPress={() => open(doctor)} />
          </View>
        </View>
        <View style={styles.clinic}>
          <IconLine icon="hospital-building">
            <Text>{doctor.clinic}</Text>
          </IconLine>
        </View>
      </View>
    </FadeIn>
  );
}

const makeStyles = (colors: ThemeColors) => StyleSheet.create({
  card: { backgroundColor: colors.surface, borderColor: colors.border, borderWidth: 1, borderRadius: radius.large, overflow: "hidden", boxShadow: shadows.card },
  header: { flexDirection: "row", alignItems: "center", gap: spacing.medium, padding: spacing.large, backgroundColor: colors.tint },
  fill: { flex: 1, gap: 2 },
  name: { color: colors.primary },
  facts: { gap: spacing.medium, padding: spacing.large },
  actions: { flexDirection: "row", gap: spacing.small, paddingHorizontal: spacing.large, paddingBottom: spacing.large },
  availability: { flex: 1, alignItems: "center", justifyContent: "center", borderRadius: radius.medium, backgroundColor: colors.background, padding: spacing.small },
  book: { minWidth: 120 },
  clinic: { padding: spacing.large, borderTopWidth: 1, borderTopColor: colors.border },
});
