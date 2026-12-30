import { ScrollView, StyleSheet } from "react-native";
import { PressScale } from "../../components/motion";
import { Text } from "../../components/Text";
import { colors, radius, spacing } from "../../components/theme";
import { localDate } from "../../format";
import { useLanguage } from "../../i18n/LanguageContext";

export function DayStrip({ days, selected, onSelect }: { days: string[]; selected: string; onSelect: (day: string) => void }) {
  const { language } = useLanguage();
  return (
    <ScrollView horizontal showsHorizontalScrollIndicator={false} contentContainerStyle={styles.row}>
      {days.map((value) => {
        const active = value === selected;
        return (
          <PressScale
            key={value}
            accessibilityRole="button"
            accessibilityState={{ selected: active }}
            onPress={() => onSelect(value)}
            style={[styles.day, active && styles.active]}
          >
            <Text variant="muted" style={active && styles.activeText}>
              {localDate(value, language, { weekday: "short" })}
            </Text>
            <Text variant="title" style={active && styles.activeText}>
              {localDate(value, language, { day: "numeric" })}
            </Text>
          </PressScale>
        );
      })}
    </ScrollView>
  );
}

const styles = StyleSheet.create({
  row: { gap: spacing.small },
  day: {
    minWidth: 62,
    alignItems: "center",
    paddingVertical: spacing.small,
    paddingHorizontal: spacing.medium,
    borderRadius: radius.medium,
    borderWidth: 1,
    borderColor: colors.border,
    backgroundColor: colors.surface,
  },
  active: { backgroundColor: colors.primary, borderColor: colors.primary },
  activeText: { color: colors.surface },
});
