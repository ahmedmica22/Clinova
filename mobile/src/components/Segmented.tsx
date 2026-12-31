import { useState } from "react";
import { Animated, Pressable, StyleSheet, View } from "react-native";
import { useLanguage } from "../i18n/LanguageContext";
import { useSpring } from "./motion";
import { Text } from "./Text";
import { gradients, radius, shadows, spacing } from "./theme";
import type { ThemeColors } from "./theme";
import { useThemeStyles } from "./ThemeContext";

const INSET = 4;

interface Props<T> {
  options: readonly { value: T; label: string }[];
  selected: T;
  onSelect: (value: T) => void;
}

// Equal parts across the screen for switching between a few views; the highlight slides to the chosen one.
export function Segmented<T extends string | number>({ options, selected, onSelect }: Props<T>) {
  const styles = useThemeStyles(makeStyles);
  const { direction } = useLanguage();
  const [width, setWidth] = useState(0);
  const index = Math.max(0, options.findIndex((option) => option.value === selected));
  const position = useSpring(index);
  const part = Math.max(0, width - INSET * 2) / options.length;
  const translateX = Animated.multiply(position, direction === "rtl" ? -part : part);
  return (
    <View style={styles.track} onLayout={(event) => setWidth(event.nativeEvent.layout.width)}>
      {width > 0 && <Animated.View style={[styles.highlight, { width: part, transform: [{ translateX }] }]} />}
      {options.map((option) => {
        const active = option.value === selected;
        return (
          <Pressable
            key={option.value}
            accessibilityRole="button"
            accessibilityState={{ selected: active }}
            onPress={() => onSelect(option.value)}
            style={styles.part}
          >
            <Text style={[styles.label, active && styles.activeLabel]}>{option.label}</Text>
          </Pressable>
        );
      })}
    </View>
  );
}

const makeStyles = (colors: ThemeColors) => StyleSheet.create({
  track: { flexDirection: "row", padding: INSET, borderRadius: radius.pill, backgroundColor: colors.tint },
  highlight: {
    position: "absolute",
    top: INSET,
    bottom: INSET,
    // No side is named: unplaced, it sits where the row starts, on the right in Arabic.
    borderRadius: radius.pill,
    backgroundColor: colors.primaryFill,
    backgroundImage: gradients.brand,
    boxShadow: shadows.raised,
  },
  part: { flex: 1, alignItems: "center", justifyContent: "center", paddingVertical: spacing.medium },
  label: { color: colors.primary, fontWeight: "700" },
  activeLabel: { color: colors.onPrimary },
});
