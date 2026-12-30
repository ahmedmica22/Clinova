import { StyleSheet, View } from "react-native";
import { Text } from "./Text";
import { colors, radius, spacing } from "./theme";

const tones = {
  tint: [colors.tint, colors.primary],
  success: [colors.successTint, colors.success],
  danger: [colors.dangerTint, colors.danger],
  light: [colors.surface, colors.primary],
} as const;

export function Pill({ label, tone = "tint" }: { label: string; tone?: keyof typeof tones }) {
  const [background, color] = tones[tone];
  return (
    <View style={[styles.pill, { backgroundColor: background }]}>
      <Text style={[styles.label, { color }]}>{label}</Text>
    </View>
  );
}

const styles = StyleSheet.create({
  pill: { alignSelf: "flex-start", borderRadius: radius.pill, paddingHorizontal: spacing.medium, paddingVertical: 3 },
  label: { fontSize: 12, fontWeight: "700", lineHeight: 18 },
});
