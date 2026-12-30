import { useRouter } from "expo-router";
import { MaterialCommunityIcons } from "@expo/vector-icons";
import { ScrollView, StyleSheet, View } from "react-native";
import type { Option } from "../../api/types";
import { FadeIn, PressScale } from "../../components/motion";
import { Text } from "../../components/Text";
import { radius, spacing } from "../../components/theme";
import type { ThemeColors } from "../../components/theme";
import { useTheme, useThemeStyles } from "../../components/ThemeContext";

export function SpecialtyTiles({ specialties }: { specialties: Option[] }) {
  const { colors } = useTheme();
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
            <View style={styles.badge}>
              <MaterialCommunityIcons name="stethoscope" size={24} color={colors.primary} />
            </View>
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
  row: { flexDirection: "row", gap: spacing.small },
  cell: { width: 112 },
  tile: {
    alignItems: "center",
    gap: spacing.small,
    backgroundColor: colors.surface,
    borderColor: colors.border,
    borderWidth: 1,
    borderRadius: radius.medium,
    paddingVertical: spacing.medium,
    paddingHorizontal: 4,
    minHeight: 108,
    justifyContent: "center",
  },
  badge: { width: 44, height: 44, borderRadius: radius.medium, backgroundColor: colors.tint, alignItems: "center", justifyContent: "center" },
  name: { textAlign: "center", fontWeight: "600" },
});
