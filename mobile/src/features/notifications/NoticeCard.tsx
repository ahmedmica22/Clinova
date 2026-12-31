import { StyleSheet, View } from "react-native";
import type { Notification } from "../../api/types";
import { Card } from "../../components/Card";
import { IconBadge } from "../../components/IconBadge";
import type { IconName } from "../../components/icons";
import { Text } from "../../components/Text";
import { spacing } from "../../components/theme";
import { useTheme } from "../../components/ThemeContext";
import { day } from "../../format";
import { useLanguage } from "../../i18n/LanguageContext";

// One icon for each kind of notice, in the order of `t.notices`.
const icons: IconName[] = [
  "bell-outline",
  "calendar-check",
  "calendar-remove",
  "calendar-sync",
  "clock-alert-outline",
  "account-clock",
  "pill",
  "shield-check-outline",
  "calendar-plus",
];

export function NoticeCard({ notice, order, onPress }: { notice: Notification; order: number; onPress: () => void }) {
  const { colors } = useTheme();
  const { t } = useLanguage();
  const unread = !notice.isRead;
  return (
    <Card order={order} tone={unread ? "tint" : "plain"} onPress={onPress}>
      <View style={styles.row}>
        <IconBadge icon={icons[notice.type] ?? "bell-outline"} tone={unread ? "brand" : "muted"} />
        <View style={styles.text}>
          <Text variant={unread ? "title" : "body"}>{t.notices[notice.type]}</Text>
          <Text variant="muted">{day(notice.createdAt)}</Text>
        </View>
        {unread && <View style={[styles.dot, { backgroundColor: colors.primary }]} />}
      </View>
    </Card>
  );
}

const styles = StyleSheet.create({
  row: { flexDirection: "row", alignItems: "center", gap: spacing.medium },
  text: { flex: 1, gap: 2 },
  dot: { width: 10, height: 10, borderRadius: 5 },
});
