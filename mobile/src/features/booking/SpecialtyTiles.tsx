import { useRouter } from "expo-router";
import { ScrollView, StyleSheet } from "react-native";
import type { Option } from "../../api/types";
import { IconBadge } from "../../components/IconBadge";
import { FadeIn, PressScale } from "../../components/motion";
import { Text } from "../../components/Text";
import { radius, shadows, spacing } from "../../components/theme";
import type { ThemeColors } from "../../components/theme";
import { useThemeStyles } from "../../components/ThemeContext";
import { specialtyIcon } from "./specialtyIcon";

export function SpecialtyTiles({ specialties }: { specialties: Option[] }) {
  const styles = useThemeStyles(makeStyles);
  const router = useRouter();
  return (
    <ScrollView horizontal showsHorizontalScrollIndicator={false} contentContainerStyle={styles.row}>
      {specialties.map((specialty, index) => (
        <FadeIn key={specialty.id} order={index + 2} style={styles.cell}>
          <PressScale
            accessibilityRole="button"
            accessibilityLabel={specialty.name}
            style={styles.tile}
            onPress={() => router.navigate({ pathname: "/explore", params: { specialtyId: specialty.id } })}
          >
            <IconBadge icon={specialtyIcon(specialty.name)} size={48} />
            <Text variant="muted" numberOfLines={2} style={styles.name}>
              {specialty.name}
            </Text>
          </PressScale>
        </FadeIn>
      ))}
    </ScrollView>
  );
}

const makeStyles = (colors: ThemeColors) => StyleSheet.create({
  row: { flexDirection: "row", gap: spacing.small, paddingVertical: 4 },
  cell: { width: 112 },
  tile: {
    alignItems: "center",
    gap: spacing.small,
    backgroundColor: colors.surface,
    borderColor: colors.border,
    borderWidth: 1,
    borderRadius: radius.large,
    paddingVertical: spacing.medium,
    paddingHorizontal: 4,
    minHeight: 112,
    justifyContent: "center",
    boxShadow: shadows.card,
  },
  name: { textAlign: "center", fontWeight: "600" },
});
