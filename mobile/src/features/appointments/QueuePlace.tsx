import { StyleSheet } from "react-native";
import { LiveTopic, type QueuePlace as Place } from "../../api/types";
import { Card } from "../../components/Card";
import { Text } from "../../components/Text";
import { colors } from "../../components/theme";
import { useLoad } from "../../components/useLoad";
import { useLanguage } from "../../i18n/LanguageContext";
import { useSession } from "../session/SessionContext";

export function QueuePlace({ appointmentId }: { appointmentId: number }) {
  const { api } = useSession();
  const { t } = useLanguage();
  const place = useLoad(`queue-${appointmentId}`, () => api.get<Place>(`/api/patient/bookings/${appointmentId}/queue`), [
    LiveTopic.Appointment,
  ]);
  if (!place.data) return null;
  return (
    <Card tone="tint" order={1}>
      <Text style={styles.number}>{place.data.ahead}</Text>
      <Text variant="title" style={styles.label} accessibilityLiveRegion="polite">
        {t.peopleAhead}
      </Text>
    </Card>
  );
}

const styles = StyleSheet.create({
  number: { color: colors.primary, fontSize: 48, lineHeight: 58, fontWeight: "800", textAlign: "center" },
  label: { textAlign: "center" },
});
