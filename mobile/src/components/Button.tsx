import { StyleSheet } from "react-native";
import { PressScale } from "./motion";
import { Text } from "./Text";
import { radius, spacing } from "./theme";
import type { ThemeColors } from "./theme";
import { useTheme, useThemeStyles } from "./ThemeContext";

interface Props {
  title: string;
  onPress: () => void;
  variant?: "filled" | "outlined" | "danger" | "light"; // light sits on a teal surface
  disabled?: boolean;
}

export function Button({ title, onPress, variant = "filled", disabled = false }: Props) {
  const { colors } = useTheme();
  const styles = useThemeStyles(makeStyles);
  const tint = variant === "danger" ? colors.danger : colors.primary;
  const background = variant === "filled" ? colors.primaryFill : variant === "light" ? colors.onPrimary : colors.surface;
  const border = variant === "outlined" ? colors.border : variant === "danger" ? colors.danger : background;
  return (
    <PressScale
      accessibilityRole="button"
      accessibilityState={{ disabled }}
      disabled={disabled}
      onPress={onPress}
      style={[styles.button, { backgroundColor: background, borderColor: border }, disabled && styles.disabled]}
    >
      <Text style={[styles.title, { color: variant === "filled" ? colors.onPrimary : variant === "light" ? colors.onLight : tint }]}>{title}</Text>
    </PressScale>
  );
}

const makeStyles = (colors: ThemeColors) => StyleSheet.create({
  button: {
    borderWidth: 1,
    borderRadius: radius.medium,
    paddingHorizontal: spacing.large,
    paddingVertical: spacing.small,
    alignItems: "center",
    justifyContent: "center",
    minHeight: 48,
  },
  disabled: { opacity: 0.45 },
  title: { fontWeight: "700" },
});
