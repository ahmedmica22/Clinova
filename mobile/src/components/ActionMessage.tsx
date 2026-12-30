import { StyleSheet, View } from "react-native";
import { Text } from "./Text";
import { radius, spacing } from "./theme";
import type { ThemeColors } from "./theme";
import { useThemeStyles } from "./ThemeContext";

export function ActionMessage({ message }: { message: { text: string; failed: boolean } | null }) {
  const styles = useThemeStyles(makeStyles);
  if (!message) return null;
  return (
    <View style={[styles.box, message.failed ? styles.failed : styles.done]}>
      <Text variant={message.failed ? "error" : "success"} accessibilityLiveRegion="polite">
        {message.text}
      </Text>
    </View>
  );
}

const makeStyles = (colors: ThemeColors) => StyleSheet.create({
  box: { borderRadius: radius.medium, padding: spacing.medium },
  failed: { backgroundColor: colors.dangerTint },
  done: { backgroundColor: colors.successTint },
});
