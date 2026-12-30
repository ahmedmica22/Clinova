import { Animated, StyleSheet, View } from "react-native";
import { useLoop } from "./motion";
import { radius, spacing } from "./theme";
import type { ThemeColors } from "./theme";
import { useThemeStyles } from "./ThemeContext";

// Placeholder cards that breathe while the data is on its way.
export function Skeleton({ label }: { label: string }) {
  const styles = useThemeStyles(makeStyles);
  const pulse = useLoop(700);
  const opacity = pulse.interpolate({ inputRange: [0, 1], outputRange: [1, 0.45] });
  return (
    <View accessible accessibilityLabel={label} style={styles.list}>
      {[0, 1, 2].map((card) => (
        <Animated.View key={card} style={[styles.card, { opacity }]}>
          <View style={[styles.line, styles.wide]} />
          <View style={[styles.line, styles.narrow]} />
        </Animated.View>
      ))}
    </View>
  );
}

const makeStyles = (colors: ThemeColors) => StyleSheet.create({
  list: { gap: spacing.medium },
  card: {
    backgroundColor: colors.surface,
    borderColor: colors.border,
    borderWidth: 1,
    borderRadius: radius.large,
    padding: spacing.large,
    gap: spacing.medium,
  },
  line: { height: 12, borderRadius: radius.pill, backgroundColor: colors.tint },
  wide: { width: "70%" },
  narrow: { width: "40%" },
});
