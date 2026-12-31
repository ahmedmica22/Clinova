import { MaterialCommunityIcons } from "@expo/vector-icons";
import { Animated, StyleSheet, View } from "react-native";
import { AppointmentStatus } from "../../api/types";
import { Button } from "../../components/Button";
import { Card } from "../../components/Card";
import { useSpring } from "../../components/motion";
import { Ripple } from "../../components/Ripple";
import { Text } from "../../components/Text";
import { gradients, radius, shadows, spacing } from "../../components/theme";
import type { ThemeColors } from "../../components/theme";
import { useTheme, useThemeStyles } from "../../components/ThemeContext";
import { localDate, time } from "../../format";
import { useLanguage } from "../../i18n/LanguageContext";

export function BookingConfirmed({ date, start, onDone }: { date: string; start: string; onDone: () => void }) {
  const styles = useThemeStyles(makeStyles);
  const { colors } = useTheme();
  const { t, language } = useLanguage();
  const pop = useSpring(1, 150);
  return (
    <Card>
      <Ripple size={96} color={colors.primary}>
        <Animated.View style={[styles.check, { transform: [{ scale: pop }] }]}>
          <MaterialCommunityIcons name="check-bold" size={44} color={colors.onPrimary} />
        </Animated.View>
      </Ripple>
      <Text variant="heading" style={styles.title} accessibilityLiveRegion="polite">
        {t.statuses[AppointmentStatus.Confirmed]}
      </Text>
      <Text style={styles.center}>{t.booked}</Text>
      <View style={styles.when}>
        <Text variant="title" style={styles.center}>
          {`${localDate(date, language, { weekday: "long", day: "numeric", month: "long" })} · ${time(start, language)}`}
        </Text>
      </View>
      <Button title={t.viewBookings} icon="calendar-check" onPress={onDone} />
    </Card>
  );
}

const makeStyles = (colors: ThemeColors) => StyleSheet.create({
  check: {
    width: 96,
    height: 96,
    borderRadius: 48,
    backgroundColor: colors.primaryFill,
    backgroundImage: gradients.brand,
    boxShadow: shadows.raised,
    alignItems: "center",
    justifyContent: "center",
  },
  title: { color: colors.primary, textAlign: "center" },
  center: { textAlign: "center" },
  when: { padding: spacing.medium, borderRadius: radius.medium, backgroundColor: colors.tint },
});
