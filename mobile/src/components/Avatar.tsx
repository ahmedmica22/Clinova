import { StyleSheet, View } from "react-native";
import { Text } from "./Text";
import { colors, radius } from "./theme";

// The first letters of the first and last words, such as "SM" for Sara Mansour.
function initials(name: string) {
  const words = name.split(" ").filter(Boolean);
  const letters = words.length > 1 ? words[0][0] + words[words.length - 1][0] : (words[0]?.[0] ?? "");
  return letters.toUpperCase();
}

export function Avatar({ name, size = 48 }: { name: string; size?: number }) {
  return (
    <View accessible={false} style={[styles.avatar, { width: size, height: size }]}>
      <Text style={[styles.letters, { fontSize: size / 3 }]}>{initials(name)}</Text>
    </View>
  );
}

const styles = StyleSheet.create({
  avatar: { backgroundColor: colors.tint, borderRadius: radius.medium, alignItems: "center", justifyContent: "center" },
  letters: { color: colors.primary, fontWeight: "800", lineHeight: undefined },
});
