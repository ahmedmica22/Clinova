import { MaterialCommunityIcons } from "@expo/vector-icons";
import { StyleSheet, View } from "react-native";
import type { IconName } from "./icons";
import { gradients } from "./theme";
import type { ThemeColors } from "./theme";
import { useTheme, useThemeStyles } from "./ThemeContext";

interface Props {
  icon: IconName;
  size?: number;
  tone?: "tint" | "brand" | "success" | "danger" | "muted";
}

// An icon in a soft rounded square.
export function IconBadge({ icon, size = 44, tone = "tint" }: Props) {
  const { colors } = useTheme();
  const styles = useThemeStyles(makeStyles);
  const color = {
    tint: colors.primary,
    brand: colors.onPrimary,
    success: colors.success,
    danger: colors.danger,
    muted: colors.muted,
  }[tone];
  return (
    <View style={[styles.badge, styles[tone], { width: size, height: size, borderRadius: size * 0.32 }]}>
      <MaterialCommunityIcons name={icon} size={size * 0.52} color={color} />
    </View>
  );
}

const makeStyles = (colors: ThemeColors) => StyleSheet.create({
  badge: { alignItems: "center", justifyContent: "center" },
  tint: { backgroundColor: colors.tint },
  brand: { backgroundColor: colors.primaryFill, backgroundImage: gradients.brand },
  success: { backgroundColor: colors.successTint },
  danger: { backgroundColor: colors.dangerTint },
  muted: { backgroundColor: colors.background },
});
