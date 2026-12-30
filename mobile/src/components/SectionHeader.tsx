import { Pressable, StyleSheet, View } from "react-native";
import { Text } from "./Text";
import { spacing } from "./theme";
import type { ThemeColors } from "./theme";
import { useThemeStyles } from "./ThemeContext";

export function SectionHeader({ title, action, onPress }: { title: string; action: string; onPress: () => void }) {
  const styles = useThemeStyles(makeStyles);
  return (
    <View style={styles.header}>
      <Text variant="title">{title}</Text>
      <Pressable accessibilityRole="link" hitSlop={spacing.medium} onPress={onPress}>
        <Text style={styles.action}>{action}</Text>
      </Pressable>
    </View>
  );
}

const makeStyles = (colors: ThemeColors) => StyleSheet.create({
  header: { flexDirection: "row", justifyContent: "space-between", alignItems: "center", marginTop: spacing.small },
  action: { color: colors.primary, fontWeight: "700" },
});
