import { Animated, type ViewStyle } from "react-native";
import { useLoop } from "./motion";

interface Props {
  size: number;
  color: string;
  position: ViewStyle;
  duration?: number;
}

// A soft circle drifting behind the content of a highlighted card.
export function Bubble({ size, color, position, duration = 3800 }: Props) {
  const drift = useLoop(duration);
  const translateY = drift.interpolate({ inputRange: [0, 1], outputRange: [0, -14] });
  return (
    <Animated.View
      style={[
        { position: "absolute", pointerEvents: "none", width: size, height: size, borderRadius: size / 2, backgroundColor: color },
        position,
        { transform: [{ translateY }] },
      ]}
    />
  );
}
