import { StyleSheet, View } from "react-native";
import type { Doctor } from "../../api/types";
import { Avatar } from "../../components/Avatar";
import { Card } from "../../components/Card";
import { Pill } from "../../components/Pill";
import { Text } from "../../components/Text";
import { spacing } from "../../components/theme";
import { friendlyDay } from "../../format";
import { useLanguage } from "../../i18n/LanguageContext";
import { useOpenDoctor } from "./useOpenDoctor";

export function DoctorCard({ doctor, order }: { doctor: Doctor; order?: number }) {
  const { t, language } = useLanguage();
  const open = useOpenDoctor();
  const rating = doctor.rating === null ? "" : `★ ${doctor.rating.toFixed(1)} · `;
  return (
    <Card order={order} onPress={() => open(doctor)}>
      <View style={styles.row}>
        <Avatar name={doctor.name} size={56} />
        <View style={styles.details}>
          <Text variant="title">{doctor.name}</Text>
          <Text variant="muted">{`${doctor.specialty} · ${doctor.area}`}</Text>
          <Text variant="accent">{`${rating}${doctor.consultationFee} ${t.currency}`}</Text>
        </View>
        {doctor.nextAvailableDate && <Pill label={friendlyDay(doctor.nextAvailableDate, language, t)} />}
      </View>
    </Card>
  );
}

const styles = StyleSheet.create({
  row: { flexDirection: "row", alignItems: "center", gap: spacing.medium },
  details: { flex: 1 },
});
