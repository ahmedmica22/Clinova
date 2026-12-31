import { MaterialCommunityIcons } from "@expo/vector-icons";
import { useState } from "react";
import { StyleSheet, View } from "react-native";
import { Chips } from "../../components/Chips";
import { Field } from "../../components/Field";
import { FadeIn, PressScale } from "../../components/motion";
import { Text } from "../../components/Text";
import { radius, spacing } from "../../components/theme";
import type { ThemeColors } from "../../components/theme";
import { useTheme, useThemeStyles } from "../../components/ThemeContext";
import { useLanguage } from "../../i18n/LanguageContext";
import { DoctorFilters, filterQuery, type Filters } from "./DoctorFilters";

interface Props {
  name: string;
  onName: (value: string) => void;
  sort: string;
  onSort: (value: string) => void;
  filters: Filters;
  onFilters: (value: Filters) => void;
}

// Where to search, the name box, and the sort and filter buttons with what they open.
export function SearchPanel({ name, onName, sort, onSort, filters, onFilters }: Props) {
  const { colors } = useTheme();
  const styles = useThemeStyles(makeStyles);
  const { t } = useLanguage();
  const [panel, setPanel] = useState<"sort" | "filters" | null>(null);
  const toggle = (next: "sort" | "filters") => setPanel(panel === next ? null : next);
  const filtered = filterQuery(filters) !== "";

  const tool = (key: "sort" | "filters", icon: "swap-vertical" | "filter-variant", label: string, active: boolean) => (
    <PressScale
      accessibilityRole="button"
      accessibilityState={{ expanded: panel === key }}
      onPress={() => toggle(key)}
      style={[styles.tool, active && styles.active]}
    >
      <MaterialCommunityIcons name={icon} size={20} color={colors.primary} />
      <Text style={styles.toolLabel}>{label}</Text>
    </PressScale>
  );

  return (
    <>
      <View style={styles.location}>
        <Text variant="muted">{t.searchingIn}</Text>
        <PressScale accessibilityRole="button" onPress={() => toggle("filters")} style={styles.place}>
          <Text style={styles.placeName}>{filters.area || filters.governorate || t.allAreas}</Text>
          <MaterialCommunityIcons name="chevron-down" size={18} color={colors.text} />
        </PressScale>
      </View>
      <Field label={t.searchByName} icon="magnify" value={name} onChangeText={onName} />
      <View style={styles.tools}>
        {tool("sort", "swap-vertical", t.sort, panel === "sort")}
        {tool("filters", "filter-variant", t.filters, panel === "filters" || filtered)}
      </View>
      {panel === "sort" && (
        <FadeIn>
          <Chips
            selected={sort}
            onSelect={onSort}
            options={[
              { value: "fee", label: t.sortFee },
              { value: "rating", label: t.sortRating },
              { value: "earliest", label: t.sortEarliest },
            ]}
          />
        </FadeIn>
      )}
      {panel === "filters" && (
        <FadeIn style={styles.filters}>
          <DoctorFilters value={filters} onChange={onFilters} onClose={() => setPanel(null)} />
        </FadeIn>
      )}
    </>
  );
}

const makeStyles = (colors: ThemeColors) => StyleSheet.create({
  location: { alignItems: "center", gap: 4 },
  filters: { gap: spacing.medium, padding: spacing.large, borderRadius: radius.large, borderWidth: 1, borderColor: colors.border, backgroundColor: colors.surface },
  place: { flexDirection: "row", alignItems: "center", gap: 4, backgroundColor: colors.tint, borderRadius: radius.medium, paddingHorizontal: spacing.medium, paddingVertical: spacing.small },
  placeName: { fontWeight: "700" },
  tools: { flexDirection: "row", gap: spacing.small },
  tool: { flex: 1, flexDirection: "row", alignItems: "center", justifyContent: "center", gap: 6, minHeight: 46, borderWidth: 1, borderColor: colors.border, borderRadius: radius.medium, backgroundColor: colors.surface },
  active: { borderColor: colors.primary, backgroundColor: colors.tint },
  toolLabel: { color: colors.primary, fontWeight: "700" },
});
