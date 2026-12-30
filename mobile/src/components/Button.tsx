import { Pressable, StyleSheet } from "react-native";
import { Text } from "./Text";
import { colors, spacing } from "./theme";

interface Props {
  title: string;
  onPress: () => void;
  variant?: "filled" | "outlined" | "danger";
  disabled?: boolean;
}

export function Button({ title, onPress, variant = "filled", disabled = false }: Props) {
  const tint = variant === "danger" ? colors.danger : colors.primary;
  const filled = variant === "filled";
  return (
    <Pressable
      accessibilityRole="button"
      accessibilityState={{ disabled }}
      disabled={disabled}
      onPress={onPress}
      style={[styles.button, { borderColor: tint, backgroundColor: filled ? tint : colors.surface }, disabled && styles.disabled]}
    >
      <Text style={[styles.title, { color: filled ? colors.surface : tint }]}>{title}</Text>
    </Pressable>
  );
}

const styles = StyleSheet.create({
  button: { borderWidth: 1, borderRadius: 8, padding: spacing.medium, alignItems: "center", minHeight: 48, justifyContent: "center" },
  disabled: { opacity: 0.5 },
  title: { fontWeight: "600" },
});
