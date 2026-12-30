import type { PropsWithChildren } from "react";
import { StyleSheet, View } from "react-native";
import { FadeIn, PressScale } from "./motion";
import { radius, spacing } from "./theme";
import type { ThemeColors } from "./theme";
import { useThemeStyles } from "./ThemeContext";

interface Props extends PropsWithChildren {
  onPress?: () => void;
  tone?: "plain" | "tint" | "primary";
  order?: number;
}

export function Card({ children, onPress, tone = "plain", order }: Props) {
  const styles = useThemeStyles(makeStyles);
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

const makeStyles = (colors: ThemeColors) => StyleSheet.create({
  card: { borderWidth: 1, borderRadius: radius.large, padding: spacing.large, gap: spacing.medium, overflow: "hidden" },
  plain: { backgroundColor: colors.surface, borderColor: colors.border },
  tint: { backgroundColor: colors.tint, borderColor: colors.tint },
  primary: { backgroundColor: colors.primaryFill, borderColor: colors.primaryFill },
});
