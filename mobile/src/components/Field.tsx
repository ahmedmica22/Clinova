import { useState } from "react";
import { StyleSheet, TextInput, View, type TextInputProps } from "react-native";
import { useLanguage } from "../i18n/LanguageContext";
import { Text } from "./Text";
import { colors, radius, spacing } from "./theme";

export function Field({ label, style, ...props }: TextInputProps & { label: string }) {
  const { direction } = useLanguage();
  const [focused, setFocused] = useState(false);
  return (
    <View style={[styles.field, focused && styles.focused]}>
      <Text variant="muted">{label}</Text>
      <TextInput
        accessibilityLabel={label}
        autoCapitalize="none"
        onFocus={() => setFocused(true)}
        onBlur={() => setFocused(false)}
        selectionColor={colors.primary}
        style={[styles.input, { textAlign: direction === "rtl" ? "right" : "left" }, style]}
        {...props}
      />
    </View>
  );
}

const styles = StyleSheet.create({
  field: {
    backgroundColor: colors.surface,
    borderColor: colors.border,
    borderWidth: 1.5,
    borderRadius: radius.medium,
    paddingHorizontal: spacing.large,
    paddingVertical: spacing.small,
  },
  focused: { borderColor: colors.primary },
  input: { color: colors.text, fontSize: 15, paddingHorizontal: 0, paddingVertical: 4 },
});
