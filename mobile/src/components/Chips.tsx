import { ScrollView, StyleSheet } from "react-native";
import { PressScale } from "./motion";
import { Text } from "./Text";
import { gradients, radius, spacing } from "./theme";
import type { ThemeColors } from "./theme";
import { useThemeStyles } from "./ThemeContext";

interface Props<T> {
  options: readonly { value: T; label: string }[];
  selected: T;
  onSelect: (value: T) => void;
}

// A scrolling row of choices where one is selected.
export function Chips<T extends string | number>({ options, selected, onSelect }: Props<T>) {
  const styles = useThemeStyles(makeStyles);
  return (
    <ScrollView horizontal showsHorizontalScrollIndicator={false} contentContainerStyle={styles.row}>
      {options.map((option) => {
        const active = option.value === selected;
        return (
          <PressScale
            key={option.value}
            accessibilityRole="button"
            accessibilityState={{ selected: active }}
            onPress={() => onSelect(option.value)}
            style={[styles.chip, active && styles.active]}
          >
            <Text style={[styles.label, active && styles.activeLabel]}>{option.label}</Text>
          </PressScale>
        );
      })}
    </ScrollView>
  );
}

const makeStyles = (colors: ThemeColors) => StyleSheet.create({
  row: { flexDirection: "row", gap: spacing.small, paddingVertical: 2 },
  chip: {
    borderRadius: radius.pill,
    paddingHorizontal: spacing.large,
    paddingVertical: spacing.small,
    backgroundColor: colors.tint,
  },
  active: { backgroundColor: colors.primaryFill, backgroundImage: gradients.brand },
  label: { color: colors.primary, fontWeight: "600" },
  activeLabel: { color: colors.onPrimary },
});
