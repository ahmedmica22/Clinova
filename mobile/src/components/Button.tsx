import { MaterialCommunityIcons } from "@expo/vector-icons";
import { ActivityIndicator, StyleSheet } from "react-native";
import type { IconName } from "./icons";
import { PressScale } from "./motion";
import { Text } from "./Text";
import { gradients, radius, shadows, spacing } from "./theme";
import type { ThemeColors } from "./theme";
import { useTheme, useThemeStyles } from "./ThemeContext";

interface Props {
  title: string;
  onPress: () => void;
  variant?: "filled" | "outlined" | "danger" | "light"; // light sits on a teal surface
  disabled?: boolean;
  busy?: boolean; // shows that the press is being worked on
  icon?: IconName;
}

export function Button({ title, onPress, variant = "filled", disabled = false, busy = false, icon }: Props) {
  const { colors } = useTheme();
  const styles = useThemeStyles(makeStyles);
  const off = disabled || busy;
  const color =
    variant === "filled" ? colors.onPrimary : variant === "light" ? colors.onLight : variant === "danger" ? colors.danger : colors.primary;
  return (
    <PressScale
      accessibilityRole="button"
      accessibilityState={{ disabled: off, busy }}
      disabled={off}
      onPress={onPress}
      style={[styles.button, styles[variant], off && styles.disabled]}
    >
      {busy ? (
        <ActivityIndicator size="small" color={color} />
      ) : (
        icon && <MaterialCommunityIcons name={icon} size={20} color={color} />
      )}
      <Text style={[styles.title, { color }]}>{title}</Text>
    </PressScale>
  );
}

const makeStyles = (colors: ThemeColors) => StyleSheet.create({
  button: {
    flexDirection: "row",
    gap: spacing.small,
    borderWidth: 1.5,
    borderRadius: radius.medium,
    paddingHorizontal: spacing.large,
    paddingVertical: spacing.small,
    alignItems: "center",
    justifyContent: "center",
    minHeight: 50,
  },
  filled: { backgroundColor: colors.primaryFill, backgroundImage: gradients.brand, borderColor: "transparent", boxShadow: shadows.raised },
  outlined: { backgroundColor: colors.surface, borderColor: colors.border },
  danger: { backgroundColor: colors.dangerTint, borderColor: "transparent" },
  light: { backgroundColor: colors.onPrimary, borderColor: colors.onPrimary },
  disabled: { opacity: 0.5, boxShadow: "none" },
  title: { fontWeight: "700", textAlign: "center" },
});
