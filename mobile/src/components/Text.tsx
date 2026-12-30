import { Text as NativeText, StyleSheet, type TextProps } from "react-native";
import { colors } from "./theme";

interface Props extends TextProps {
  variant?: "body" | "heading" | "title" | "muted" | "accent" | "error" | "success";
}

export function Text({ variant = "body", style, ...props }: Props) {
  return <NativeText style={[styles[variant], style]} {...props} />;
}

const styles = StyleSheet.create({
  body: { color: colors.text, fontSize: 15, lineHeight: 22 },
  heading: { color: colors.text, fontSize: 26, fontWeight: "800", lineHeight: 34 },
  title: { color: colors.text, fontSize: 17, fontWeight: "700", lineHeight: 24 },
  muted: { color: colors.muted, fontSize: 13, lineHeight: 19 },
  accent: { color: colors.amber, fontSize: 13, fontWeight: "700" },
  error: { color: colors.danger, fontSize: 14 },
  success: { color: colors.success, fontSize: 14, fontWeight: "600" },
});
