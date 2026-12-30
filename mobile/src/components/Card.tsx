import type { PropsWithChildren } from "react";
import { Pressable, StyleSheet, View } from "react-native";
import { colors, spacing } from "./theme";

export function Card({ children, onPress }: PropsWithChildren<{ onPress?: () => void }>) {
  if (!onPress) return <View style={styles.card}>{children}</View>;
  return (
    <Pressable accessibilityRole="button" style={styles.card} onPress={onPress}>
      {children}
    </Pressable>
  );
}

const styles = StyleSheet.create({
  card: {
    backgroundColor: colors.surface,
    borderColor: colors.border,
    borderWidth: 1,
    borderRadius: 10,
    padding: spacing.large,
    gap: spacing.small,
  },
});
