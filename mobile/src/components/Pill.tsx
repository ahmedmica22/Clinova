import { StyleSheet, View } from "react-native";
import { Text } from "./Text";
import { radius, spacing } from "./theme";
import type { ThemeColors } from "./theme";
import { useTheme, useThemeStyles } from "./ThemeContext";

const getTones = (colors: ThemeColors) => ({
  tint: [colors.tint, colors.primary],
  success: [colors.successTint, colors.success],
  danger: [colors.dangerTint, colors.danger],
  light: [colors.onPrimary, colors.onLight],
} as const);

export function Pill({ label, tone = "tint" }: { label: string; tone?: "tint" | "success" | "danger" | "light" }) {
  const { colors } = useTheme();
  const styles = useThemeStyles(makeStyles);
  const tones = getTones(colors);
  const [background, color] = tones[tone];
  return (
    <View style={[styles.pill, { backgroundColor: background }]}>
      <Text style={[styles.label, { color }]}>{label}</Text>
    </View>
  );
}

const makeStyles = (colors: ThemeColors) => StyleSheet.create({
  pill: { alignSelf: "flex-start", borderRadius: radius.pill, paddingHorizontal: spacing.medium, paddingVertical: 3 },
  label: { fontSize: 12, fontWeight: "700", lineHeight: 18 },
});
