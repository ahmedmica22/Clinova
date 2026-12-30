import type { PropsWithChildren } from "react";
import { RefreshControl, ScrollView, StyleSheet, useWindowDimensions } from "react-native";
import { useSafeAreaInsets } from "react-native-safe-area-context";
import { spacing } from "./theme";
import type { ThemeColors } from "./theme";
import { useTheme, useThemeStyles } from "./ThemeContext";

interface Props extends PropsWithChildren {
  onRefresh?: () => void;
  refreshing?: boolean;
  noHeader?: boolean; // keeps clear of the status bar when there is no header
}

export function Screen({ children, onRefresh, refreshing = false, noHeader = false }: Props) {
  const { colors } = useTheme();
  const styles = useThemeStyles(makeStyles);
  const insets = useSafeAreaInsets();
  const { width } = useWindowDimensions();
  return (
    <ScrollView
      style={styles.screen}
      contentContainerStyle={[
        styles.content,
        { paddingHorizontal: width < 380 ? 14 : spacing.large, maxWidth: 720, width: "100%", alignSelf: "center" },
        noHeader && { paddingTop: insets.top + spacing.medium },
      ]}
      keyboardShouldPersistTaps="handled"
      automaticallyAdjustKeyboardInsets
      showsVerticalScrollIndicator={false}
      refreshControl={
        onRefresh && (
          <RefreshControl refreshing={refreshing} onRefresh={onRefresh} colors={[colors.primary]} tintColor={colors.primary} />
        )
      }
    >
      {children}
    </ScrollView>
  );
}

const makeStyles = (colors: ThemeColors) => StyleSheet.create({
  screen: { flex: 1, backgroundColor: colors.background },
  content: { padding: spacing.large, paddingBottom: spacing.xlarge * 2, gap: spacing.medium },
});
