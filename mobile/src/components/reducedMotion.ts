import { useSyncExternalStore } from "react";
import { AccessibilityInfo } from "react-native";

// The device setting is read once and shared, so screens do not each start by moving and then stop.
let reduced = false;
const listeners = new Set<() => void>();

function update(value: boolean) {
  reduced = value;
  listeners.forEach((listener) => listener());
}

AccessibilityInfo.isReduceMotionEnabled().then(update, () => undefined);
AccessibilityInfo.addEventListener("reduceMotionChanged", update);

function subscribe(listener: () => void) {
  listeners.add(listener);
  return () => listeners.delete(listener);
}

// True for people who turned animations off on their device.
export const useReducedMotion = () => useSyncExternalStore(subscribe, () => reduced, () => reduced);
