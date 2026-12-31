import { AppointmentStatus } from "../../api/types";
import type { ThemeColors } from "../../components/theme";

// The colour family of each appointment state, for its label and its card edge.
export function toneOf(status: number) {
  if (status === AppointmentStatus.Completed) return "success" as const;
  if (status === AppointmentStatus.Cancelled || status === AppointmentStatus.NoShow) return "danger" as const;
  return "tint" as const;
}

export const stripeOf = (status: number, colors: ThemeColors) =>
  ({ success: colors.success, danger: colors.danger, tint: colors.primary })[toneOf(status)];
