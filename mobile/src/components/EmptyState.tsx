import { StyleSheet, View } from "react-native";
import { MaterialCommunityIcons } from "@expo/vector-icons";
import { useLanguage } from "../i18n/LanguageContext";
import { FadeIn } from "./motion";
import { Text } from "./Text";
import { spacing } from "./theme";
import type { ThemeColors } from "./theme";
import { useTheme, useThemeStyles } from "./ThemeContext";

// A calm placeholder for a list with nothing in it.
export function EmptyState() {
  const { colors } = useTheme();
  const styles = useThemeStyles(makeStyles);
  const { t } = useLanguage();
  return (
    <FadeIn style={styles.box}>
      <View style={styles.circle}>
        <MaterialCommunityIcons name="clipboard-text-outline" size={28} color={colors.primary} />
      </View>
      <Text variant="muted">{t.empty}</Text>
    </FadeIn>
  );
}

const makeStyles = (colors: ThemeColors) => StyleSheet.create({
  box: { alignItems: "center", gap: spacing.medium, paddingVertical: spacing.xlarge },
  circle: {
    width: 56,
    height: 56,
    borderRadius: 28,
    alignItems: "center",
    justifyContent: "center",
    backgroundColor: colors.tint,
  },
});
