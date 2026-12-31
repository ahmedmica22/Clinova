import { MaterialCommunityIcons } from "@expo/vector-icons";
import { Pressable, StyleSheet, View } from "react-native";
import type { Session } from "../../api/types";
import { chevrons } from "../../components/icons";
import { FadeIn, PressScale } from "../../components/motion";
import { Text } from "../../components/Text";
import { gradients, radius, shadows, spacing } from "../../components/theme";
import type { ThemeColors } from "../../components/theme";
import { useTheme, useThemeStyles } from "../../components/ThemeContext";
import { friendlyDay, time } from "../../format";
import { useLanguage } from "../../i18n/LanguageContext";

interface Props {
  days: string[];
  sessions: Session[][]; // the open sessions of each day, in the order of `days`
  selected: string | null;
  onSelect: (day: string) => void;
  onPrevious?: () => void; // left out on the first page
  onNext?: () => void; // left out on the last page
}

// Days side by side, each with its hours and a button to pick it.
export function DayColumns({ days, sessions, selected, onSelect, onPrevious, onNext }: Props) {
  const styles = useThemeStyles(makeStyles);
  const { t, language, direction } = useLanguage();
  const arrows = chevrons(direction);
  return (
    <View style={styles.row}>
      <Arrow icon={arrows.back} label={t.previous} onPress={onPrevious} />
      {days.map((value, index) => {
        const open = sessions[index] ?? [];
        const empty = open.length === 0;
        return (
          <FadeIn key={value} order={index} style={[styles.column, value === selected && styles.selected]}>
            <View style={styles.header}>
              <Text style={styles.onPrimary}>{friendlyDay(value, language, t)}</Text>
            </View>
            <View style={styles.hours}>
              {empty && <Text variant="muted" style={styles.center}>{t.noTimes}</Text>}
              {open.map((session) => (
                <View key={session.id}>
                  <Text style={styles.time}>{time(session.start, language)}</Text>
                  <Text variant="muted" style={styles.center}>{t.to}</Text>
                  <Text style={styles.time}>{time(session.end, language)}</Text>
                </View>
              ))}
            </View>
            <PressScale
              accessibilityRole="button"
              accessibilityState={{ disabled: empty, selected: value === selected }}
              disabled={empty}
              onPress={() => onSelect(value)}
              style={[styles.book, empty && styles.closed]}
            >
              <Text style={styles.onPrimary}>{t.book}</Text>
            </PressScale>
          </FadeIn>
        );
      })}
      <Arrow icon={arrows.forward} label={t.next} onPress={onNext} />
    </View>
  );
}

function Arrow({ icon, label, onPress }: { icon: "chevron-left" | "chevron-right"; label: string; onPress?: () => void }) {
  const { colors } = useTheme();
  return (
    <Pressable
      accessibilityRole="button"
      accessibilityLabel={label}
      accessibilityState={{ disabled: !onPress }}
      disabled={!onPress}
      hitSlop={spacing.small}
      onPress={onPress}
      style={{ alignSelf: "center", opacity: onPress ? 1 : 0.3 }}
    >
      <MaterialCommunityIcons name={icon} size={26} color={colors.muted} />
    </Pressable>
  );
}

const makeStyles = (colors: ThemeColors) => StyleSheet.create({
  row: { flexDirection: "row", alignItems: "stretch", gap: 6 },
  column: { flex: 1, borderWidth: 2, borderColor: colors.border, borderRadius: radius.medium, overflow: "hidden", backgroundColor: colors.surface },
  selected: { borderColor: colors.primary, boxShadow: shadows.raised },
  header: { minHeight: 52, alignItems: "center", justifyContent: "center", padding: 4, backgroundColor: colors.primaryFill, backgroundImage: gradients.brand },
  onPrimary: { color: colors.onPrimary, fontWeight: "700", textAlign: "center" },
  hours: { flex: 1, justifyContent: "center", gap: spacing.small, paddingVertical: spacing.large, paddingHorizontal: 4 },
  time: { fontWeight: "700", textAlign: "center" },
  center: { textAlign: "center" },
  book: { alignItems: "center", paddingVertical: spacing.medium, backgroundColor: colors.primaryFill },
  closed: { backgroundColor: colors.muted, opacity: 0.45 },
});
