// The design colours and shapes. The web app mirrors them in ClinovaTheme.cs.
export const colors = {
  primary: "#087F8C",
  primaryFill: "#087F8C",
  onPrimary: "#FFFFFF",
  primaryDark: "#066673",
  onLight: "#066673", // text on a white button or pill, in both themes
  tint: "#E0F5F3",
  background: "#F6F8FB",
  surface: "#FFFFFF",
  text: "#172B4D",
  muted: "#64748B",
  border: "#E2E8F0",
  amber: "#A16207",
  star: "#F5A623",
  danger: "#DC2626",
  dangerTint: "#FDECEC",
  success: "#16A34A",
  successTint: "#E7F6EC",
};

export type ThemeColors = typeof colors;

export const darkColors: ThemeColors = {
  primary: "#63D5CB",
  primaryFill: "#087F8C",
  onPrimary: "#FFFFFF",
  primaryDark: "#8DE7DD",
  onLight: "#066673",
  tint: "#173B40",
  background: "#101820",
  surface: "#1B2732",
  text: "#E8F0F7",
  muted: "#A8B9C8",
  border: "#344553",
  amber: "#F5C36B",
  star: "#FFC247",
  danger: "#FF8585",
  dangerTint: "#49272D",
  success: "#74DB9B",
  successTint: "#203E32",
};

export const spacing = { small: 8, medium: 12, large: 16, xlarge: 24 };

export const radius = { medium: 14, large: 20, pill: 999 };
