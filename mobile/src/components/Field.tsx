import { MaterialCommunityIcons } from "@expo/vector-icons";
import { useState } from "react";
import { Pressable, StyleSheet, TextInput, View, type TextInputProps } from "react-native";
import { useLanguage } from "../i18n/LanguageContext";
import type { IconName } from "./icons";
import { Text } from "./Text";
import { radius, spacing } from "./theme";
import type { ThemeColors } from "./theme";
import { useTheme, useThemeStyles } from "./ThemeContext";


interface Props extends TextInputProps {
  label: string;
  icon?: IconName;
  hint?: string;
  hintMet?: boolean; // turns the hint green once the value satisfies it
}

// A labelled input. A secret value gets a button to show or hide it.
export function Field({ label, icon, hint, hintMet = false, secureTextEntry = false, multiline, style, ...props }: Props) {
  const { colors } = useTheme();
  const styles = useThemeStyles(fieldStyles);
  const { t, direction } = useLanguage();
  const [focused, setFocused] = useState(false);
  const [revealed, setRevealed] = useState(false);
  const accent = focused ? colors.primary : colors.muted;
  return (
    <View style={styles.field}>
      <Text style={[styles.label, focused && { color: colors.primary }]}>{label}</Text>
      <View style={[styles.box, multiline && styles.tall, focused && styles.focused]}>
        {icon && <MaterialCommunityIcons name={icon} size={20} color={accent} />}
        <TextInput
          accessibilityLabel={label}
          autoCapitalize="none"
          onFocus={() => setFocused(true)}
          onBlur={() => setFocused(false)}
          selectionColor={colors.primary}
          placeholderTextColor={colors.muted}
          secureTextEntry={secureTextEntry && !revealed}
          multiline={multiline}
          style={[styles.input, { textAlign: direction === "rtl" ? "right" : "left" }, multiline && styles.tallInput, style]}
          {...props}
        />
        {secureTextEntry && (
          <Pressable
            accessibilityRole="button"
            accessibilityLabel={revealed ? t.hidePassword : t.showPassword}
            hitSlop={spacing.medium}
            onPress={() => setRevealed(!revealed)}
          >
            <MaterialCommunityIcons name={revealed ? "eye-off-outline" : "eye-outline"} size={20} color={accent} />
          </Pressable>
        )}
      </View>
      {hint && (
        <View style={styles.hint}>
          <MaterialCommunityIcons
            name={hintMet ? "check-circle" : "information-outline"}
            size={16}
            color={hintMet ? colors.success : colors.muted}
          />
          <Text style={[styles.hintText, hintMet && { color: colors.success }]}>{hint}</Text>
        </View>
      )}
    </View>
  );
}

// Shared with the other inputs, so they all look alike.
export const fieldStyles = (colors: ThemeColors) => StyleSheet.create({
  field: { gap: 6 },
  label: { color: colors.text, fontSize: 13, fontWeight: "600" },
  box: {
    flexDirection: "row",
    alignItems: "center",
    gap: spacing.small,
    minHeight: 52,
    paddingHorizontal: spacing.medium,
    backgroundColor: colors.surface,
    borderColor: colors.border,
    borderWidth: 1.5,
    borderRadius: radius.medium,
  },
  focused: { borderColor: colors.primary, boxShadow: `0px 0px 0px 4px ${colors.tint}` },
  tall: { alignItems: "flex-start", minHeight: 104 },
  input: { flex: 1, minWidth: 0, color: colors.text, fontSize: 16, paddingHorizontal: 0, paddingVertical: spacing.medium, outlineWidth: 0 },
  tallInput: { minHeight: 100, textAlignVertical: "top" },
  hint: { flexDirection: "row", gap: 6 },
  hintText: { flex: 1, color: colors.muted, fontSize: 12, lineHeight: 18 },
});
