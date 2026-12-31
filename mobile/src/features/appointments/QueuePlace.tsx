import { useFocusEffect } from "expo-router";
import { useCallback, useEffect } from "react";
import { StyleSheet, View } from "react-native";
import { type Appointment, type QueuePlace as Place } from "../../api/types";
import { Card } from "../../components/Card";
import { Ripple } from "../../components/Ripple";
import { Text } from "../../components/Text";
import type { ThemeColors } from "../../components/theme";
import { useTheme, useThemeStyles } from "../../components/ThemeContext";
import { useLoad } from "../../components/useLoad";
import { useLanguage } from "../../i18n/LanguageContext";
import { useSession } from "../session/SessionContext";

// The queue moves while the patient waits.
const REFRESH_MS = 30_000;

export function QueuePlace({ appointment, onChanged }: { appointment: Appointment; onChanged: () => void }) {
  const styles = useThemeStyles(makeStyles);
  const { colors } = useTheme();
  const { api } = useSession();
  const { t } = useLanguage();
  const place = useLoad(`queue-${appointment.id}`, () =>
    api.get<Place>(`/api/patient/bookings/${appointment.id}/queue`),
  );
  // Pulling to refresh reloads the appointment, so the place in the queue is read again with it.
  useEffect(place.reload, [appointment, place.reload]);
  useFocusEffect(
    useCallback(() => {
      const timer = setInterval(place.reload, REFRESH_MS);
      return () => clearInterval(timer);
    }, [place.reload]),
  );
  // Being called in also changes what the rest of the screen should show.
  const status = place.data?.status;
  useEffect(() => {
    if (status !== undefined && status !== appointment.status) onChanged();
  }, [status]);
  if (!place.data) return null;
  return (
    <Card tone="tint" order={1}>
      <Ripple size={96} color={colors.primary}>
        <View style={styles.circle}>
          <Text style={styles.number}>{place.data.ahead}</Text>
        </View>
      </Ripple>
      <Text variant="title" style={styles.label} accessibilityLiveRegion="polite">
        {t.peopleAhead}
      </Text>
    </Card>
  );
}

const makeStyles = (colors: ThemeColors) => StyleSheet.create({
  circle: { width: 96, height: 96, borderRadius: 48, alignItems: "center", justifyContent: "center", backgroundColor: colors.surface },
  number: { color: colors.primary, fontSize: 44, lineHeight: 54, fontWeight: "800", textAlign: "center" },
  label: { textAlign: "center" },
});
