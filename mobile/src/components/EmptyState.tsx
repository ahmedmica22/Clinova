import { MaterialCommunityIcons } from "@expo/vector-icons";
import { Animated, StyleSheet, View } from "react-native";
import { useLanguage } from "../i18n/LanguageContext";
import { Button } from "./Button";
import type { IconName } from "./icons";
import { FadeIn, useLoop } from "./motion";
import { Text } from "./Text";
import { spacing } from "./theme";
import type { ThemeColors } from "./theme";
import { useTheme, useThemeStyles } from "./ThemeContext";

export interface EmptyContent {
  icon?: IconName;
  message?: string;
  action?: { title: string; onPress: () => void };
}

// A calm placeholder for a list with nothing in it.
export function EmptyState({ icon = "clipboard-text-outline", message, action }: EmptyContent) {
  const { colors } = useTheme();
  const styles = useThemeStyles(makeStyles);
  const { t } = useLanguage();
  const float = useLoop(1800);
  const translateY = float.interpolate({ inputRange: [0, 1], outputRange: [0, -8] });
  return (
    <FadeIn style={styles.box}>
      <Animated.View style={[styles.halo, { transform: [{ translateY }] }]}>
        <View style={styles.circle}>
          <MaterialCommunityIcons name={icon} size={34} color={colors.primary} />
        </View>
      </Animated.View>
      <Text variant="muted" style={styles.message}>{message ?? t.empty}</Text>
      {action && <Button title={action.title} onPress={action.onPress} />}
    </FadeIn>
  );
}

const makeStyles = (colors: ThemeColors) => StyleSheet.create({
  box: { alignItems: "center", gap: spacing.large, paddingVertical: spacing.xlarge * 1.5 },
  halo: {
    width: 104,
    height: 104,
    borderRadius: 52,
    borderWidth: 1.5,
    borderStyle: "dashed",
    borderColor: colors.primary + "55",
    alignItems: "center",
    justifyContent: "center",
  },
  circle: {
    width: 80,
    height: 80,
    borderRadius: 40,
    alignItems: "center",
    justifyContent: "center",
    backgroundColor: colors.tint,
  },
  message: { textAlign: "center", fontSize: 15, lineHeight: 22 },
});
