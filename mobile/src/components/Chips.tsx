import { Pressable, ScrollView, StyleSheet } from "react-native";
import { Text } from "./Text";
import { colors, spacing } from "./theme";

interface Props<T> {
  options: readonly { value: T; label: string }[];
  selected: T;
  onSelect: (value: T) => void;
}

// A horizontal row of choices where one is selected.
export function Chips<T extends string | number>({ options, selected, onSelect }: Props<T>) {
  return (
    <ScrollView horizontal showsHorizontalScrollIndicator={false} contentContainerStyle={styles.row}>
      {options.map((option) => {
        const active = option.value === selected;
        return (
          <Pressable
            key={option.value}
            accessibilityRole="button"
            accessibilityState={{ selected: active }}
            onPress={() => onSelect(option.value)}
            style={[styles.chip, active && styles.active]}
          >
            <Text style={active && styles.activeText}>{option.label}</Text>
          </Pressable>
        );
      })}
    </ScrollView>
  );
}

const styles = StyleSheet.create({
  row: { gap: spacing.small },
  chip: { borderColor: colors.border, borderWidth: 1, borderRadius: 20, paddingHorizontal: spacing.large, paddingVertical: spacing.small, backgroundColor: colors.surface },
  active: { backgroundColor: colors.primary, borderColor: colors.primary },
  activeText: { color: colors.surface },
});
