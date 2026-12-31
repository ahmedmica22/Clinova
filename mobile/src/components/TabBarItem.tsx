import { MaterialCommunityIcons } from "@expo/vector-icons";
import { Animated, Pressable, StyleSheet, Text, View, useWindowDimensions } from "react-native";
import type { IconName } from "./icons";
import { useSpring } from "./motion";
import { gradients, radius } from "./theme";
import type { ThemeColors } from "./theme";
import { useTheme, useThemeStyles } from "./ThemeContext";

interface Props {
  title: string;
  icon: IconName;
  focused: boolean;
  onPress: () => void;
  onLongPress: () => void;
}

// One tab. The highlight grows behind the icon of the chosen one, and the icon lifts.
export function TabBarItem({ title, icon, focused, onPress, onLongPress }: Props) {
  const { colors } = useTheme();
  const styles = useThemeStyles(makeStyles);
  const { width } = useWindowDimensions();
  const chosen = useSpring(focused ? 1 : 0);
  const scale = chosen.interpolate({ inputRange: [0, 1], outputRange: [1, 1.08] });
  return (
    <Pressable
      accessibilityRole="tab"
      accessibilityState={{ selected: focused }}
      accessibilityLabel={title}
      style={styles.tab}
      onPress={onPress}
      onLongPress={onLongPress}
    >
      <View style={styles.icon}>
        <Animated.View style={[styles.highlight, { opacity: chosen, transform: [{ scaleX: chosen }] }]} />
        <Animated.View style={{ transform: [{ scale }] }}>
          <MaterialCommunityIcons name={icon} size={23} color={focused ? colors.onPrimary : colors.muted} />
        </Animated.View>
      </View>
      <Text
        numberOfLines={1}
        style={[styles.label, { fontSize: width < 370 ? 10 : 11 }, focused && styles.activeLabel]}
      >
        {title}
      </Text>
    </Pressable>
  );
}

const makeStyles = (colors: ThemeColors) => StyleSheet.create({
  tab: { flex: 1, minWidth: 0, alignItems: "center", justifyContent: "center", gap: 3, minHeight: 52 },
  icon: { width: 56, height: 32, alignItems: "center", justifyContent: "center" },
  highlight: {
    position: "absolute",
    top: 0,
    bottom: 0,
    start: 0,
    end: 0,
    borderRadius: radius.pill,
    backgroundColor: colors.primaryFill,
    backgroundImage: gradients.brand,
  },
  label: { color: colors.muted, fontWeight: "500", textAlign: "center" },
  activeLabel: { color: colors.primary, fontWeight: "800" },
});
