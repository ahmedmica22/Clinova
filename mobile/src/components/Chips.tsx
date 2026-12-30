import { ScrollView, StyleSheet, View } from "react-native";
import { PressScale } from "./motion";
import { Text } from "./Text";
import { radius, spacing } from "./theme";
import type { ThemeColors } from "./theme";
import { useThemeStyles } from "./ThemeContext";

interface Props<T> {
  options: readonly { value: T; label: string }[];
  selected: T;
  onSelect: (value: T) => void;
  stretch?: boolean; // equal widths across the screen, for switching between two views
}

// A row of choices where one is selected.
export function Chips<T extends string | number>({ options, selected, onSelect, stretch = false }: Props<T>) {
  const styles = useThemeStyles(makeStyles);
  const chips = options.map((option) => {
    const active = option.value === selected;
    return (
      <PressScale
        key={option.value}
        accessibilityRole="button"
        accessibilityState={{ selected: active }}
        onPress={() => onSelect(option.value)}
        style={[styles.chip, active && styles.active, stretch && styles.stretched]}
      >
        <Text style={[styles.label, active && styles.activeLabel]}>{option.label}</Text>
      </PressScale>
    );
  });
  if (stretch) return <View style={styles.row}>{chips}</View>;
  return (
    <ScrollView horizontal showsHorizontalScrollIndicator={false} contentContainerStyle={styles.row}>
      {chips}
    </ScrollView>
  );
}

const makeStyles = (colors: ThemeColors) => StyleSheet.create({
  row: { flexDirection: "row", gap: spacing.small },
  chip: { borderRadius: radius.pill, paddingHorizontal: spacing.large, paddingVertical: spacing.small, backgroundColor: colors.tint },
  stretched: { flex: 1, alignItems: "center", paddingVertical: spacing.medium },
  active: { backgroundColor: colors.primaryFill },
  label: { color: colors.primary, fontWeight: "600" },
  activeLabel: { color: colors.onPrimary },
});
