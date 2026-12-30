import type { ReactNode } from "react";
import { StyleSheet, View } from "react-native";
import { Text } from "./Text";
import { spacing } from "./theme";

// A label on one side and its value on the other.
export function Row({ label, children }: { label: string; children: ReactNode }) {
  return (
    <View style={styles.row}>
      <Text variant="muted">{label}</Text>
      {typeof children === "string" || typeof children === "number" ? <Text style={styles.value}>{children}</Text> : children}
    </View>
  );
}

const styles = StyleSheet.create({
  row: { flexDirection: "row", justifyContent: "space-between", alignItems: "center", gap: spacing.medium },
  value: { fontWeight: "700", flexShrink: 1 },
});
