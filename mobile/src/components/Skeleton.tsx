import { Animated, StyleSheet, View } from "react-native";
import { useLoop } from "./motion";
import { radius, spacing } from "./theme";
import type { ThemeColors } from "./theme";
import { useThemeStyles } from "./ThemeContext";

// Placeholder cards, shaped like a person and two lines, that breathe while the data is on its way.
export function Skeleton({ label, count = 3 }: { label: string; count?: number }) {
  const styles = useThemeStyles(makeStyles);
  const pulse = useLoop(700);
  const opacity = pulse.interpolate({ inputRange: [0, 1], outputRange: [1, 0.45] });
  return (
    <View accessible accessibilityLabel={label} style={styles.list}>
      {Array.from({ length: count }, (_, card) => (
        <Animated.View key={card} style={[styles.card, { opacity }]}>
          <View style={styles.circle} />
          <View style={styles.lines}>
            <View style={[styles.line, styles.wide]} />
            <View style={[styles.line, styles.narrow]} />
          </View>
        </Animated.View>
      ))}
    </View>
  );
}

const makeStyles = (colors: ThemeColors) => StyleSheet.create({
  list: { gap: spacing.medium },
  card: {
    flexDirection: "row",
    alignItems: "center",
    gap: spacing.medium,
    backgroundColor: colors.surface,
    borderColor: colors.border,
    borderWidth: 1,
    borderRadius: radius.large,
    padding: spacing.large,
  },
  circle: { width: 52, height: 52, borderRadius: 26, backgroundColor: colors.tint },
  lines: { flex: 1, gap: spacing.medium },
  line: { height: 12, borderRadius: radius.pill, backgroundColor: colors.tint },
  wide: { width: "80%" },
  narrow: { width: "45%" },
});
