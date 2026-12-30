import { MaterialCommunityIcons } from "@expo/vector-icons";
import type { PropsWithChildren } from "react";
import { StyleSheet, View } from "react-native";
import { spacing } from "./theme";
import { useTheme } from "./ThemeContext";

interface Props extends PropsWithChildren {
  icon: keyof typeof MaterialCommunityIcons.glyphMap;
}

// One fact with its icon.
export function IconLine({ icon, children }: Props) {
  const { colors } = useTheme();
  return (
    <View style={styles.row}>
      <MaterialCommunityIcons name={icon} size={22} color={colors.primary} />
      <View style={styles.text}>{children}</View>
    </View>
  );
}

const styles = StyleSheet.create({
  row: { flexDirection: "row", gap: spacing.medium },
  text: { flex: 1 },
});
