import type { PropsWithChildren } from "react";
import { StyleSheet, View } from "react-native";
import { FadeIn, PressScale } from "./motion";
import { gradients, radius, shadows, spacing } from "./theme";
import type { ThemeColors } from "./theme";
import { useThemeStyles } from "./ThemeContext";

interface Props extends PropsWithChildren {
  onPress?: () => void;
  tone?: "plain" | "tint" | "primary";
  order?: number;
  stripe?: string; // a coloured edge that says what state the content is in
}

export function Card({ children, onPress, tone = "plain", order, stripe }: Props) {
  const styles = useThemeStyles(makeStyles);
  const style = [styles.card, styles[tone], stripe ? { borderStartWidth: 4, borderStartColor: stripe } : null];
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

const makeStyles = (colors: ThemeColors) => StyleSheet.create({
  card: { borderWidth: 1, borderRadius: radius.large, padding: spacing.large, gap: spacing.medium, overflow: "hidden" },
  plain: { backgroundColor: colors.surface, borderColor: colors.border, boxShadow: shadows.card },
  tint: { backgroundColor: colors.tint, borderColor: colors.tint },
  primary: { backgroundColor: colors.primaryFill, backgroundImage: gradients.brand, borderWidth: 0, boxShadow: shadows.raised },
});
