import { StyleSheet, View } from "react-native";
import { Card } from "../../components/Card";
import { Pill } from "../../components/Pill";
import { Text } from "../../components/Text";
import { spacing } from "../../components/theme";
import type { ThemeColors } from "../../components/theme";
import { useThemeStyles } from "../../components/ThemeContext";
import { useLanguage } from "../../i18n/LanguageContext";

export function MenuRow({ title, badge, onPress }: { title: string; badge?: number; onPress: () => void }) {
  const styles = useThemeStyles(makeStyles);
  const { direction } = useLanguage();
  return (
    <Card onPress={onPress}>
      <View style={styles.row}>
        <Text variant="title" style={styles.title}>
          {title}
        </Text>
        {badge ? <Pill label={String(badge)} tone="danger" /> : null}
        <Text style={styles.chevron}>{direction === "rtl" ? "‹" : "›"}</Text>
      </View>
    </Card>
  );
}

const makeStyles = (colors: ThemeColors) => StyleSheet.create({
  row: { flexDirection: "row", alignItems: "center", gap: spacing.medium },
  title: { flex: 1 },
  chevron: { color: colors.primary, fontSize: 24, lineHeight: 26 },
});
