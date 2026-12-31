import { MaterialCommunityIcons } from "@expo/vector-icons";
import { StyleSheet, View } from "react-native";
import { Card } from "../../components/Card";
import { IconBadge } from "../../components/IconBadge";
import { chevrons, type IconName } from "../../components/icons";
import { Pill } from "../../components/Pill";
import { Text } from "../../components/Text";
import { spacing } from "../../components/theme";
import { useTheme } from "../../components/ThemeContext";
import { useLanguage } from "../../i18n/LanguageContext";

interface Props {
  icon: IconName;
  title: string;
  badge?: number;
  order?: number;
  onPress: () => void;
}

export function MenuRow({ icon, title, badge, order, onPress }: Props) {
  const { colors } = useTheme();
  const { direction } = useLanguage();
  return (
    <Card onPress={onPress} order={order}>
      <View style={styles.row}>
        <IconBadge icon={icon} />
        <Text variant="title" style={styles.title}>
          {title}
        </Text>
        {/* Its own box keeps the pill centred; on its own it lines up with the top. */}
        {badge ? <View><Pill label={String(badge)} tone="danger" /></View> : null}
        <MaterialCommunityIcons name={chevrons(direction).forward} size={24} color={colors.muted} />
      </View>
    </Card>
  );
}

const styles = StyleSheet.create({
  row: { flexDirection: "row", alignItems: "center", gap: spacing.medium },
  title: { flex: 1 },
});
