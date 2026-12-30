import { StyleSheet, TextInput, View, type TextInputProps } from "react-native";
import { useLanguage } from "../i18n/LanguageContext";
import { Text } from "./Text";
import { colors, spacing } from "./theme";

export function Field({ label, style, ...props }: TextInputProps & { label: string }) {
  const { direction } = useLanguage();
  return (
    <View style={styles.field}>
      <Text variant="muted">{label}</Text>
      <TextInput
        accessibilityLabel={label}
        autoCapitalize="none"
        style={[styles.input, { textAlign: direction === "rtl" ? "right" : "left" }, style]}
        {...props}
      />
    </View>
  );
}

const styles = StyleSheet.create({
  field: { gap: 4 },
  input: {
    backgroundColor: colors.surface,
    borderColor: colors.border,
    borderWidth: 1,
    borderRadius: 8,
    padding: spacing.medium,
    color: colors.text,
  },
});
