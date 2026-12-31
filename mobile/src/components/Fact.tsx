import { MaterialCommunityIcons } from "@expo/vector-icons";
import type { ReactNode } from "react";
import { StyleSheet, View } from "react-native";
import type { IconName } from "./icons";
import { Text } from "./Text";
import { radius, spacing } from "./theme";
import type { ThemeColors } from "./theme";
import { useTheme, useThemeStyles } from "./ThemeContext";

// A small tile with one named value; tiles share a row and wrap.
export function Fact({ icon, label, value }: { icon: IconName; label: string; value: string }) {
  const { colors } = useTheme();
  const styles = useThemeStyles(makeStyles);
  return (
    <View style={styles.fact}>
      <View style={styles.label}>
        <MaterialCommunityIcons name={icon} size={16} color={colors.primary} />
        <Text variant="muted" style={styles.small}>{label}</Text>
      </View>
      <Text style={styles.value}>{value}</Text>
    </View>
  );
}

export function Facts({ children }: { children: ReactNode }) {
  return <View style={rows.row}>{children}</View>;
}

const rows = StyleSheet.create({
  row: { flexDirection: "row", flexWrap: "wrap", gap: spacing.small },
});

const makeStyles = (colors: ThemeColors) => StyleSheet.create({
  fact: { flexGrow: 1, flexBasis: "45%", gap: 2, padding: spacing.medium, borderRadius: radius.medium, backgroundColor: colors.background },
  label: { flexDirection: "row", alignItems: "center", gap: 6 },
  small: { fontSize: 12, lineHeight: 17 },
  value: { fontWeight: "700", fontSize: 14 },
});
