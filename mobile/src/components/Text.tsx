import { Text as NativeText, StyleSheet, type TextProps } from "react-native";
import { colors } from "./theme";

interface Props extends TextProps {
  variant?: "body" | "title" | "muted" | "error" | "success";
}

export function Text({ variant = "body", style, ...props }: Props) {
  return <NativeText style={[styles[variant], style]} {...props} />;
}

const styles = StyleSheet.create({
  body: { color: colors.text, fontSize: 15 },
  title: { color: colors.text, fontSize: 18, fontWeight: "600" },
  muted: { color: colors.muted, fontSize: 13 },
  error: { color: colors.danger, fontSize: 14 },
  success: { color: colors.success, fontSize: 14 },
});
