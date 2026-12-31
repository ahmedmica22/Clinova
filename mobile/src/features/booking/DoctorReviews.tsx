import { StyleSheet, View } from "react-native";
import type { Page, PublicReview } from "../../api/types";
import { Card } from "../../components/Card";
import { Stars } from "../../components/Stars";
import { Text } from "../../components/Text";
import { radius, spacing } from "../../components/theme";
import type { ThemeColors } from "../../components/theme";
import { useThemeStyles } from "../../components/ThemeContext";
import { useLoad } from "../../components/useLoad";
import { day } from "../../format";
import { useLanguage } from "../../i18n/LanguageContext";
import { useSession } from "../session/SessionContext";

export function DoctorReviews({ doctorId, rating }: { doctorId: string; rating: number | null }) {
  const styles = useThemeStyles(makeStyles);
  const { api } = useSession();
  const { t } = useLanguage();
  const reviews = useLoad(`reviews-${doctorId}`, () => api.get<Page<PublicReview>>(`/api/catalog/doctors/${doctorId}/reviews`));
  if (!reviews.data?.items.length) return null;
  return (
    <Card order={4}>
      <Text variant="title">{t.patientReviews}</Text>
      <Text variant="muted" style={styles.center}>{`${t.fromVisitors} ${reviews.data.total} ${t.visitors}`}</Text>
      {rating !== null && (
        <View style={styles.summary}>
          <Stars value={rating} size={30} />
          <Text variant="muted">{t.overallRating}</Text>
        </View>
      )}
      {reviews.data.items.map((review, index) => (
        <View key={index} style={styles.review}>
          <Stars value={review.rating} />
          {review.comment ? <Text>{`"${review.comment}"`}</Text> : null}
          <Text variant="muted">{day(review.createdAt)}</Text>
        </View>
      ))}
    </Card>
  );
}

const makeStyles = (colors: ThemeColors) => StyleSheet.create({
  center: { textAlign: "center" },
  summary: { alignItems: "center", gap: spacing.small, backgroundColor: colors.background, borderRadius: radius.medium, padding: spacing.large },
  review: { gap: 4, borderTopWidth: 1, borderTopColor: colors.border, paddingTop: spacing.medium },
});
