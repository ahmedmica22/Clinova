import { StyleSheet } from "react-native";
import { PressScale } from "./motion";
import { Text } from "./Text";
import { colors, radius, spacing } from "./theme";

interface Props {
  title: string;
  onPress: () => void;
  variant?: "filled" | "outlined" | "danger" | "light"; // light sits on a teal surface
  disabled?: boolean;
}

export function Button({ title, onPress, variant = "filled", disabled = false }: Props) {
  const tint = variant === "danger" ? colors.danger : colors.primary;
  const background = variant === "filled" ? colors.primary : colors.surface;
  const border = variant === "light" ? colors.surface : variant === "outlined" ? colors.border : tint;
  return (
    <PressScale
      accessibilityRole="button"
      accessibilityState={{ disabled }}
      disabled={disabled}
      onPress={onPress}
      style={[styles.button, { backgroundColor: background, borderColor: border }, disabled && styles.disabled]}
    >
      <Text style={[styles.title, { color: variant === "filled" ? colors.surface : tint }]}>{title}</Text>
    </PressScale>
  );
}

const styles = StyleSheet.create({
  button: {
    borderWidth: 1,
    borderRadius: radius.medium,
    paddingHorizontal: spacing.large,
    paddingVertical: spacing.medium,
    alignItems: "center",
    justifyContent: "center",
    minHeight: 52,
  },
  disabled: { opacity: 0.45 },
  title: { fontWeight: "700" },
});
