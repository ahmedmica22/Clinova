import { MaterialCommunityIcons } from "@expo/vector-icons";
import { Animated, StyleSheet, View } from "react-native";
import { PressScale, useSpring } from "./motion";
import { useTheme } from "./ThemeContext";

// Five stars to tap. Always left to right, like every row of stars in the app.
export function StarPicker({ value, onChange }: { value: number; onChange: (value: number) => void }) {
  // Written inline: a style sheet rejects `direction` on the web.
  return (
    <View style={{ flexDirection: "row", justifyContent: "center", direction: "ltr" }}>
      {[1, 2, 3, 4, 5].map((star) => (
        <Star key={star} star={star} filled={star <= value} selected={star === value} onPress={() => onChange(star)} />
      ))}
    </View>
  );
}

function Star({ star, filled, selected, onPress }: { star: number; filled: boolean; selected: boolean; onPress: () => void }) {
  const { colors } = useTheme();
  const on = useSpring(filled ? 1 : 0, star * 30);
  const scale = on.interpolate({ inputRange: [0, 1], outputRange: [0.86, 1] });
  return (
    <PressScale accessibilityRole="button" accessibilityLabel={`${star} ★`} accessibilityState={{ selected }}
      onPress={onPress} style={styles.star}>
      <Animated.View style={{ transform: [{ scale }] }}>
        <MaterialCommunityIcons name={filled ? "star" : "star-outline"} size={40} color={colors.star} />
      </Animated.View>
    </PressScale>
  );
}

const styles = StyleSheet.create({
  star: { padding: 4 },
});
