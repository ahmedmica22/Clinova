import { useEffect, useState, type PropsWithChildren } from "react";
import {
  Animated,
  Easing,
  Pressable,
  type PressableProps,
  type StyleProp,
  type ViewStyle,
} from "react-native";
import { useReducedMotion } from "./reducedMotion";

interface FadeInProps extends PropsWithChildren {
  order?: number; // later items in a list start a little later
  style?: StyleProp<ViewStyle>;
}

// Content rises into place as it arrives.
export function FadeIn({ order = 0, style, children }: FadeInProps) {
  const reduced = useReducedMotion();
  const [progress] = useState(() => new Animated.Value(reduced ? 1 : 0));
  useEffect(() => {
    Animated.timing(progress, {
      toValue: 1,
      duration: reduced ? 0 : 420,
      delay: reduced ? 0 : Math.min(order, 6) * 70,
      easing: Easing.out(Easing.cubic),
      useNativeDriver: true,
    }).start();
  }, [progress, order, reduced]);
  const translateY = progress.interpolate({ inputRange: [0, 1], outputRange: [18, 0] });
  const scale = progress.interpolate({ inputRange: [0, 1], outputRange: [0.97, 1] });
  return (
    <Animated.View style={[style, { opacity: progress, transform: [{ translateY }, { scale }] }]}>{children}</Animated.View>
  );
}

// A value that springs from 0 to 1 when it appears, or whenever `target` changes.
export function useSpring(target = 1, delay = 0) {
  const reduced = useReducedMotion();
  const [value] = useState(() => new Animated.Value(reduced ? target : 0));
  useEffect(() => {
    if (reduced) {
      value.setValue(target);
      return;
    }
    Animated.spring(value, { toValue: target, delay, speed: 12, bounciness: 9, useNativeDriver: true }).start();
  }, [value, target, delay, reduced]);
  return value;
}

// A value that goes from 0 to 1 and back for as long as the screen lives.
export function useLoop(duration: number) {
  const reduced = useReducedMotion();
  const [value] = useState(() => new Animated.Value(0));
  useEffect(() => {
    if (reduced) return;
    const step = (toValue: number) =>
      Animated.timing(value, { toValue, duration, easing: Easing.inOut(Easing.quad), useNativeDriver: true });
    const loop = Animated.loop(Animated.sequence([step(1), step(0)]));
    loop.start();
    return () => loop.stop();
  }, [value, duration, reduced]);
  return value;
}

const AnimatedPressable = Animated.createAnimatedComponent(Pressable);

// A pressable that gives way slightly under the finger; with reduced motion it only dims.
export function PressScale({ style, ...props }: Omit<PressableProps, "style"> & { style?: StyleProp<ViewStyle> }) {
  const reduced = useReducedMotion();
  const [pressed] = useState(() => new Animated.Value(0));
  const to = (toValue: number) =>
    Animated.spring(pressed, { toValue, speed: 40, bounciness: 8, useNativeDriver: true }).start();
  const scale = pressed.interpolate({ inputRange: [0, 1], outputRange: [1, 0.96] });
  const opacity = pressed.interpolate({ inputRange: [0, 1], outputRange: [1, 0.75] });
  const feedback = !reduced ? { transform: [{ scale }] } : props.disabled ? null : { opacity };
  return <AnimatedPressable {...props} onPressIn={() => to(1)} onPressOut={() => to(0)} style={[style, feedback]} />;
}

// A value that runs from 0 to 1 again and again, for rings spreading outwards.
export function useRepeat(duration: number) {
  const reduced = useReducedMotion();
  const [value] = useState(() => new Animated.Value(0));
  useEffect(() => {
    if (reduced) return;
    const loop = Animated.loop(
      Animated.timing(value, { toValue: 1, duration, easing: Easing.out(Easing.quad), useNativeDriver: true }),
    );
    loop.start();
    return () => loop.stop();
  }, [value, duration, reduced]);
  return value;
}
