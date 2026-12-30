import { MaterialCommunityIcons } from "@expo/vector-icons";
import type { BottomTabBarProps } from "expo-router/js-tabs";
import { Pressable, StyleSheet, Text, View, useWindowDimensions } from "react-native";
import { radius, spacing } from "./theme";
import type { ThemeColors } from "./theme";
import { useTheme, useThemeStyles } from "./ThemeContext";

const icons = {
  index: "home-variant-outline",
  explore: "magnify",
  appointments: "calendar-blank-outline",
  account: "account-outline",
} as const;

export function PatientTabBar({ state, descriptors, emitter, navigateToTab, insets }: BottomTabBarProps) {
  const { colors } = useTheme();
  const styles = useThemeStyles(makeStyles);
  const { width } = useWindowDimensions();
  return (
    <View style={[styles.bar, { paddingBottom: Math.max(insets.bottom, spacing.small) }]}>
      {state.routes.map((route, index) => {
        const focused = state.index === index;
        const title = descriptors[route.key].options.title ?? route.name;
        const icon = icons[route.name as keyof typeof icons] ?? "circle-outline";
        const color = focused ? colors.primaryDark : colors.muted;
        return (
          <Pressable
            key={route.key}
            accessibilityRole="tab"
            accessibilityState={{ selected: focused }}
            accessibilityLabel={title}
            style={styles.tab}
            onPress={() => {
              const event = emitter.emit({ type: "tabPress", target: route.key, canPreventDefault: true });
              if (!focused && !event.defaultPrevented) navigateToTab(route.key);
            }}
            onLongPress={() => emitter.emit({ type: "tabLongPress", target: route.key })}
          >
            <View style={[styles.icon, focused && styles.activeIcon]}>
              <MaterialCommunityIcons name={icon} size={24} color={color} />
            </View>
            <Text numberOfLines={1} style={[styles.label, { color, fontSize: width < 370 ? 10 : 11 }, focused && styles.activeLabel]}>
              {title}
            </Text>
          </Pressable>
        );
      })}
    </View>
  );
}

const makeStyles = (colors: ThemeColors) => StyleSheet.create({
  bar: {
    flexDirection: "row",
    backgroundColor: colors.surface,
    borderTopColor: colors.border,
    borderTopWidth: StyleSheet.hairlineWidth,
    paddingTop: 6,
    paddingHorizontal: 4,
  },
  tab: { flex: 1, minWidth: 0, alignItems: "center", justifyContent: "center", gap: 2, minHeight: 52 },
  icon: { width: 48, height: 30, borderRadius: radius.pill, alignItems: "center", justifyContent: "center" },
  activeIcon: { backgroundColor: colors.tint },
  label: { fontWeight: "500", textAlign: "center" },
  activeLabel: { fontWeight: "700" },
});
