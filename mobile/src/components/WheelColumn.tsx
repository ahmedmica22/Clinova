import { useRef } from "react";
import { Pressable, ScrollView, StyleSheet, type ScrollViewInstance } from "react-native";
import { Text } from "./Text";
import { radius, spacing } from "./theme";
import type { ThemeColors } from "./theme";
import { useThemeStyles } from "./ThemeContext";

const ROW = 44;

interface Props {
  options: readonly { value: number; label: string }[];
  selected: number;
  onSelect: (value: number) => void;
}

// One scrolling list of a picker, opened at its chosen row.
export function WheelColumn({ options, selected, onSelect }: Props) {
  const styles = useThemeStyles(makeStyles);
  const list = useRef<ScrollViewInstance>(null);
  const index = options.findIndex((option) => option.value === selected);
  return (
    <ScrollView
      ref={list}
      style={styles.column}
      showsVerticalScrollIndicator={false}
      onLayout={() => list.current?.scrollTo({ y: Math.max(0, index - 2) * ROW, animated: false })}
    >
      {options.map((option) => {
        const active = option.value === selected;
        return (
          <Pressable
            key={option.value}
            accessibilityRole="button"
            accessibilityState={{ selected: active }}
            onPress={() => onSelect(option.value)}
            style={[styles.row, active && styles.active]}
          >
            <Text style={active && styles.activeText}>{option.label}</Text>
          </Pressable>
        );
      })}
    </ScrollView>
  );
}

const makeStyles = (colors: ThemeColors) => StyleSheet.create({
  column: { flex: 1, height: ROW * 5 },
  row: { height: ROW, alignItems: "center", justifyContent: "center", borderRadius: radius.medium, paddingHorizontal: spacing.small },
  active: { backgroundColor: colors.primaryFill },
  activeText: { color: colors.onPrimary, fontWeight: "700" },
});
