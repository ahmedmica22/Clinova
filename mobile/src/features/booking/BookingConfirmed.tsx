import { useEffect, useState } from "react";
import { Animated, StyleSheet } from "react-native";
import { Button } from "../../components/Button";
import { Card } from "../../components/Card";
import { Text } from "../../components/Text";
import { colors, spacing } from "../../components/theme";
import { localDate, time } from "../../format";
import { useLanguage } from "../../i18n/LanguageContext";

export function BookingConfirmed({ date, start, onDone }: { date: string; start: string; onDone: () => void }) {
  const { t, language } = useLanguage();
  const [pop] = useState(() => new Animated.Value(0));
  useEffect(() => {
    Animated.spring(pop, { toValue: 1, speed: 4, bounciness: 16, delay: 150, useNativeDriver: true }).start();
  }, [pop]);
  return (
    <Card tone="tint">
      <Animated.View style={[styles.check, { transform: [{ scale: pop }] }]}>
        <Text style={styles.tick}>✓</Text>
      </Animated.View>
      <Text variant="heading" style={styles.title} accessibilityLiveRegion="polite">
        {t.statuses[1]}
      </Text>
      <Text style={styles.center}>{t.booked}</Text>
      <Text variant="title" style={styles.center}>
        {`${localDate(date, language, { weekday: "long", day: "numeric", month: "long" })} · ${time(start)}`}
      </Text>
      <Button title={t.viewBookings} onPress={onDone} />
    </Card>
  );
}

const styles = StyleSheet.create({
  check: {
    alignSelf: "center",
    width: 84,
    height: 84,
    borderRadius: 42,
    backgroundColor: colors.primary,
    alignItems: "center",
    justifyContent: "center",
    marginVertical: spacing.medium,
  },
  tick: { color: colors.surface, fontSize: 40, lineHeight: 50, fontWeight: "800" },
  title: { color: colors.primary, textAlign: "center" },
  center: { textAlign: "center" },
});
