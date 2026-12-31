import { MaterialCommunityIcons } from "@expo/vector-icons";
import { StyleSheet, View } from "react-native";
import { FadeIn } from "./motion";
import { Text } from "./Text";
import { radius, spacing } from "./theme";
import type { ThemeColors } from "./theme";
import { useTheme, useThemeStyles } from "./ThemeContext";
import type { ActionOutcome } from "./useAction";

export function ActionMessage({ message }: { message: ActionOutcome | null }) {
  const { colors } = useTheme();
  const styles = useThemeStyles(makeStyles);
  if (!message) return null;
  return (
    <FadeIn key={message.text}>
      <View style={[styles.box, message.failed ? styles.failed : styles.done]}>
        <MaterialCommunityIcons name={message.failed ? "alert-circle-outline" : "check-circle-outline"} size={20}
          color={message.failed ? colors.danger : colors.success} />
        <Text variant={message.failed ? "error" : "success"} style={styles.text} accessibilityLiveRegion="polite">
          {message.text}
        </Text>
      </View>
    </FadeIn>
  );
}

const makeStyles = (colors: ThemeColors) => StyleSheet.create({
  box: { flexDirection: "row", alignItems: "center", gap: spacing.small, borderRadius: radius.medium, padding: spacing.medium },
  text: { flex: 1 },
  failed: { backgroundColor: colors.dangerTint },
  done: { backgroundColor: colors.successTint },
});
