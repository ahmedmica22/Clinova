import { MaterialCommunityIcons } from "@expo/vector-icons";
import { useState } from "react";
import { Modal, Pressable, StyleSheet, View } from "react-native";
import { localDate } from "../format";
import { useLanguage } from "../i18n/LanguageContext";
import { Button } from "./Button";
import { useReducedMotion } from "./reducedMotion";
import { fieldStyles } from "./Field";
import { Text } from "./Text";
import { radius, spacing } from "./theme";
import type { ThemeColors } from "./theme";
import { useTheme, useThemeStyles } from "./ThemeContext";
import { WheelColumn } from "./WheelColumn";

const pad = (value: number) => String(value).padStart(2, "0");
const YEARS = 110;

interface Props {
  label: string;
  value: string; // YYYY-MM-DD, or empty until chosen
  onChange: (value: string) => void;
}

// A past date chosen from day, month and year lists instead of typed.
export function DateField({ label, value, onChange }: Props) {
  const { colors } = useTheme();
  const field = useThemeStyles(fieldStyles);
  const styles = useThemeStyles(makeStyles);
  const { t, language, direction } = useLanguage();
  const [open, setOpen] = useState(false);
  const reduced = useReducedMotion();
  const [draft, setDraft] = useState({ year: 2000, month: 1, day: 1 });

  const thisYear = new Date().getFullYear();
  const daysInMonth = new Date(draft.year, draft.month, 0).getDate();
  const day = Math.min(draft.day, daysInMonth); // 31 January stays valid after choosing February
  const numbers = (count: number, from: (index: number) => number) =>
    Array.from({ length: count }, (_, index) => ({ value: from(index), label: String(from(index)) }));

  function show() {
    const [year, month, chosenDay] = value.split("-").map(Number);
    if (value) setDraft({ year, month, day: chosenDay });
    setOpen(true);
  }

  function confirm() {
    onChange(`${draft.year}-${pad(draft.month)}-${pad(day)}`);
    setOpen(false);
  }

  return (
    <View style={field.field}>
      <Text style={field.label}>{label}</Text>
      <Pressable accessibilityRole="button" accessibilityLabel={label} onPress={show} style={field.box}>
        <MaterialCommunityIcons name="calendar-blank-outline" size={20} color={colors.muted} />
        <Text style={[styles.value, !value && { color: colors.muted }]}>
          {value ? localDate(value, language, { day: "numeric", month: "long", year: "numeric" }) : t.chooseDate}
        </Text>
      </Pressable>
      <Modal visible={open} transparent animationType={reduced ? "none" : "slide"} onRequestClose={() => setOpen(false)}>
        <Pressable accessibilityLabel={t.close} style={styles.backdrop} onPress={() => setOpen(false)} />
        <View style={[styles.sheet, { direction }]}>
          <View style={styles.grabber} />
          <Text variant="title">{label}</Text>
          <View style={styles.columns}>
            <WheelColumn
              options={numbers(daysInMonth, (index) => index + 1)}
              selected={day}
              onSelect={(next) => setDraft({ ...draft, day: next })}
            />
            <WheelColumn
              options={Array.from({ length: 12 }, (_, index) => ({
                value: index + 1,
                label: localDate(`2000-${pad(index + 1)}-01`, language, { month: "long" }),
              }))}
              selected={draft.month}
              onSelect={(month) => setDraft({ ...draft, month })}
            />
            <WheelColumn
              options={numbers(YEARS, (index) => thisYear - index)}
              selected={draft.year}
              onSelect={(year) => setDraft({ ...draft, year })}
            />
          </View>
          <Button title={t.done} onPress={confirm} />
        </View>
      </Modal>
    </View>
  );
}

const makeStyles = (colors: ThemeColors) => StyleSheet.create({
  value: { flex: 1, fontSize: 16, paddingVertical: spacing.medium },
  backdrop: { flex: 1, backgroundColor: "rgba(0,0,0,0.45)" },
  sheet: {
    backgroundColor: colors.surface,
    borderTopLeftRadius: radius.large,
    borderTopRightRadius: radius.large,
    padding: spacing.large,
    paddingBottom: spacing.xlarge,
    gap: spacing.medium,
  },
  columns: { flexDirection: "row", gap: spacing.small },
  grabber: { alignSelf: "center", width: 44, height: 5, borderRadius: radius.pill, backgroundColor: colors.border },
});
