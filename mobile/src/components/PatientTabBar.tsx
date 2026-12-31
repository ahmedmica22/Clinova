import type { BottomTabBarProps } from "expo-router/js-tabs";
import { StyleSheet, View } from "react-native";
import type { IconName } from "./icons";
import { TabBarItem } from "./TabBarItem";
import { radius, shadows, spacing } from "./theme";
import type { ThemeColors } from "./theme";
import { useThemeStyles } from "./ThemeContext";

// Outlined until chosen, then filled.
const icons: Record<string, [IconName, IconName]> = {
  index: ["home-variant-outline", "home-variant"],
  explore: ["magnify", "magnify"],
  appointments: ["calendar-blank-outline", "calendar-blank"],
  account: ["account-outline", "account"],
};

export function PatientTabBar({ state, descriptors, emitter, navigateToTab, insets }: BottomTabBarProps) {
  const styles = useThemeStyles(makeStyles);
  return (
    <View style={[styles.bar, { paddingBottom: Math.max(insets.bottom, spacing.small) }]}>
      {state.routes.map((route, index) => {
        const focused = state.index === index;
        const [outline, filled] = icons[route.name] ?? ["circle-outline", "circle"];
        return (
          <TabBarItem
            key={route.key}
            title={descriptors[route.key].options.title ?? route.name}
            icon={focused ? filled : outline}
            focused={focused}
            onPress={() => {
              const event = emitter.emit({ type: "tabPress", target: route.key, canPreventDefault: true });
              if (!focused && !event.defaultPrevented) navigateToTab(route.key);
            }}
            onLongPress={() => emitter.emit({ type: "tabLongPress", target: route.key })}
          />
        );
      })}
    </View>
  );
}

const makeStyles = (colors: ThemeColors) => StyleSheet.create({
  bar: {
    flexDirection: "row",
    backgroundColor: colors.surface,
    borderTopStartRadius: radius.large,
    borderTopEndRadius: radius.large,
    paddingTop: spacing.small,
    paddingHorizontal: 4,
    boxShadow: shadows.card,
    borderTopColor: colors.border,
    borderTopWidth: StyleSheet.hairlineWidth,
  },
});
