import { useEffect, useState } from "react";
import { Animated } from "react-native";
import { colors } from "./theme";

// The dot that springs up above the chosen tab.
export function TabDot({ focused }: { focused: boolean }) {
  const [scale] = useState(() => new Animated.Value(focused ? 1 : 0));
  useEffect(() => {
    Animated.spring(scale, { toValue: focused ? 1 : 0, bounciness: 14, useNativeDriver: true }).start();
  }, [focused, scale]);
  return <Animated.View style={{ width: 8, height: 8, borderRadius: 4, backgroundColor: colors.primary, transform: [{ scale }] }} />;
}
