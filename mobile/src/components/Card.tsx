import type { PropsWithChildren } from "react";
import { StyleSheet, View } from "react-native";
import { FadeIn, PressScale } from "./motion";
import { colors, radius, spacing } from "./theme";

interface Props extends PropsWithChildren {
  onPress?: () => void;
  tone?: "plain" | "tint" | "primary";
  order?: number;
}

export function Card({ children, onPress, tone = "plain", order }: Props) {
  const style = [styles.card, styles[tone]];
  return (
    <FadeIn order={order}>
      {onPress ? (
        <PressScale accessibilityRole="button" style={style} onPress={onPress}>
          {children}
        </PressScale>
      ) : (
        <View style={style}>{children}</View>
      )}
    </FadeIn>
  );
}

const styles = StyleSheet.create({
  card: { borderWidth: 1, borderRadius: radius.large, padding: spacing.large, gap: spacing.small, overflow: "hidden" },
  plain: { backgroundColor: colors.surface, borderColor: colors.border },
  tint: { backgroundColor: colors.tint, borderColor: colors.tint },
  primary: { backgroundColor: colors.primary, borderColor: colors.primary },
});
