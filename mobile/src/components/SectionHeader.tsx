import { MaterialCommunityIcons } from "@expo/vector-icons";
import { Pressable, StyleSheet, View } from "react-native";
import { useLanguage } from "../i18n/LanguageContext";
import { chevrons } from "./icons";
import { Text } from "./Text";
import { spacing } from "./theme";
import type { ThemeColors } from "./theme";
import { useTheme, useThemeStyles } from "./ThemeContext";

export function SectionHeader({ title, action, onPress }: { title: string; action: string; onPress: () => void }) {
  const { colors } = useTheme();
  const styles = useThemeStyles(makeStyles);
  const { direction } = useLanguage();
  return (
    <View style={styles.header}>
      <Text variant="title">{title}</Text>
      <Pressable accessibilityRole="link" hitSlop={spacing.medium} onPress={onPress} style={styles.link}>
        <Text style={styles.action}>{action}</Text>
        <MaterialCommunityIcons name={chevrons(direction).forward} size={18} color={colors.primary} />
      </Pressable>
    </View>
  );
}

const makeStyles = (colors: ThemeColors) => StyleSheet.create({
  header: { flexDirection: "row", justifyContent: "space-between", alignItems: "center", marginTop: spacing.small },
  link: { flexDirection: "row", alignItems: "center" },
  action: { color: colors.primary, fontWeight: "700" },
});
