import { StyleSheet, View } from "react-native";
import type { Doctor } from "../../api/types";
import { Stars } from "../../components/Stars";
import { Text } from "../../components/Text";
import { spacing } from "../../components/theme";
import { useLanguage } from "../../i18n/LanguageContext";

export function RatingLine({ doctor }: { doctor: Doctor }) {
  const { t } = useLanguage();
  if (doctor.rating === null) return <Text variant="muted">{t.noReviews}</Text>;
  return (
    <View style={styles.row}>
      <Stars value={doctor.rating} />
      <Text variant="muted">{`${t.fromVisitors} ${doctor.reviewCount} ${t.visitors}`}</Text>
    </View>
  );
}

const styles = StyleSheet.create({
  row: { flexDirection: "row", flexWrap: "wrap", alignItems: "center", gap: spacing.small },
});
