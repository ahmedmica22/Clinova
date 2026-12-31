import type { MaterialCommunityIcons } from "@expo/vector-icons";

export type IconName = keyof typeof MaterialCommunityIcons.glyphMap;

// Arrows point with the reading direction.
export const chevrons = (direction: "ltr" | "rtl") =>
  direction === "rtl"
    ? ({ back: "chevron-right", forward: "chevron-left" } as const)
    : ({ back: "chevron-left", forward: "chevron-right" } as const);
