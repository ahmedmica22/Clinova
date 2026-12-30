import { MaterialCommunityIcons } from "@expo/vector-icons";
import { View } from "react-native";
import { useTheme } from "./ThemeContext";

const nameFor = (value: number, star: number) =>
  value >= star - 0.25 ? "star" : value >= star - 0.75 ? "star-half-full" : "star-outline";

// Five stars with halves. Always left to right, so a half star fills the correct side in Arabic too.
export function Stars({ value, size = 18 }: { value: number; size?: number }) {
  const { colors } = useTheme();
  return (
    <View accessible accessibilityLabel={`${value.toFixed(1)} / 5`} style={{ flexDirection: "row", direction: "ltr" }}>
      {[1, 2, 3, 4, 5].map((star) => (
        <MaterialCommunityIcons key={star} name={nameFor(value, star)} size={size} color={colors.star} />
      ))}
    </View>
  );
}

