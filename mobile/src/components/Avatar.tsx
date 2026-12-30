import { Image, StyleSheet, View } from "react-native";
import { Text } from "./Text";
import { radius } from "./theme";
import type { ThemeColors } from "./theme";
import { useTheme, useThemeStyles } from "./ThemeContext";

// The first letters of the first and last words, such as "SM" for Sara Mansour.
function initials(name: string) {
  const words = name.split(" ").filter(Boolean);
  const letters = words.length > 1 ? words[0][0] + words[words.length - 1][0] : (words[0]?.[0] ?? "");
  return letters.toUpperCase();
}

interface Props {
  name: string;
  size?: number;
  round?: boolean;
  photo?: string; // drawn over the initials, which stay when there is no picture
}

export function Avatar({ name, size = 48, round = false, photo }: Props) {
  const { colors } = useTheme();
  const styles = useThemeStyles(makeStyles);
  return (
    <View accessible={false} style={[styles.avatar, { width: size, height: size }, round && { borderRadius: size / 2, backgroundColor: colors.surface }]}>
      <Text style={[styles.letters, { fontSize: size / 3 }]}>{initials(name)}</Text>
      {photo ? <Image source={{ uri: photo }} style={StyleSheet.absoluteFill} /> : null}
    </View>
  );
}

const makeStyles = (colors: ThemeColors) => StyleSheet.create({
  avatar: {
    backgroundColor: colors.tint,
    borderRadius: radius.medium,
    alignItems: "center",
    justifyContent: "center",
    overflow: "hidden",
  },
  letters: { color: colors.primary, fontWeight: "800", lineHeight: undefined },
});
