import type { PropsWithChildren } from "react";
import { Animated, StyleSheet, View } from "react-native";
import { useRepeat } from "./motion";

// Rings that spread from behind its content, to draw the eye to something live.
export function Ripple({ size, color, children }: PropsWithChildren<{ size: number; color: string }>) {
  const wave = useRepeat(1900);
  const ring = {
    width: size,
    height: size,
    borderRadius: size / 2,
    borderWidth: 2,
    borderColor: color,
    opacity: wave.interpolate({ inputRange: [0, 0.15, 1], outputRange: [0, 0.7, 0] }),
    transform: [{ scale: wave.interpolate({ inputRange: [0, 1], outputRange: [1, 1.45] }) }],
  };
  return (
    <View style={[styles.box, { width: size * 1.5, height: size * 1.5 }]}>
      <Animated.View style={[styles.ring, ring]} />
      {children}
    </View>
  );
}

const styles = StyleSheet.create({
  box: { alignSelf: "center", alignItems: "center", justifyContent: "center" },
  ring: { position: "absolute", pointerEvents: "none" },
});
