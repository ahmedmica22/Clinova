import { useRouter } from "expo-router";
import { StyleSheet, View } from "react-native";
import type { Option } from "../../api/types";
import { FadeIn, PressScale } from "../../components/motion";
import { Text } from "../../components/Text";
import { colors, radius, spacing } from "../../components/theme";

export function SpecialtyTiles({ specialties }: { specialties: Option[] }) {
  const router = useRouter();
  return (
    <View style={styles.row}>
      {specialties.map((specialty, index) => (
        <FadeIn key={specialty.id} order={index + 2} style={styles.cell}>
          <PressScale
            accessibilityRole="button"
            accessibilityLabel={specialty.name}
            style={styles.tile}
            onPress={() => router.navigate({ pathname: "/explore", params: { specialtyId: specialty.id } })}
          >
            <View style={styles.badge}>
              <Text style={styles.letter}>{specialty.name.slice(0, 1).toUpperCase()}</Text>
            </View>
            <Text variant="muted" numberOfLines={1}>
              {specialty.name}
            </Text>
          </PressScale>
        </FadeIn>
      ))}
    </View>
  );
}

const styles = StyleSheet.create({
  row: { flexDirection: "row", gap: spacing.small },
  cell: { flex: 1 },
  tile: {
    alignItems: "center",
    gap: spacing.small,
    backgroundColor: colors.surface,
    borderColor: colors.border,
    borderWidth: 1,
    borderRadius: radius.medium,
    paddingVertical: spacing.medium,
    paddingHorizontal: 4,
  },
  badge: { width: 44, height: 44, borderRadius: radius.medium, backgroundColor: colors.tint, alignItems: "center", justifyContent: "center" },
  letter: { color: colors.primary, fontSize: 20, lineHeight: 26, fontWeight: "800" },
});
