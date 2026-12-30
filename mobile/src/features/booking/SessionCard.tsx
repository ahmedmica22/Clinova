import { useState } from "react";
import { StyleSheet, View } from "react-native";
import { BookingType, type Session } from "../../api/types";
import { Button } from "../../components/Button";
import { Card } from "../../components/Card";
import { FadeIn, PressScale } from "../../components/motion";
import { Pill } from "../../components/Pill";
import { Text } from "../../components/Text";
import { colors, radius, spacing } from "../../components/theme";
import { time } from "../../format";
import { useLanguage } from "../../i18n/LanguageContext";

interface Props {
  session: Session;
  order: number;
  busy: boolean;
  onChoose: (slotId: number | null, start: string) => void;
}

// A queue session takes a place; a fixed session takes one of its free times after confirming it.
export function SessionCard({ session, order, busy, onChoose }: Props) {
  const { t } = useLanguage();
  const [chosenId, setChosenId] = useState<number | null>(null);
  const free = session.slots.filter((slot) => slot.available);
  const chosen = free.find((slot) => slot.id === chosenId); // forgotten once someone else takes it
  const queue = session.type === BookingType.Queue;
  return (
    <Card order={order}>
      <View style={styles.header}>
        <Text variant="title">{`${time(session.start)} - ${time(session.end)}`}</Text>
        <Pill label={queue ? t.queueBooking : t.fixedBooking} />
      </View>
      {queue ? (
        <Button title={t.joinQueue} disabled={busy} onPress={() => onChoose(null, session.start)} />
      ) : (
        <>
          <View style={styles.slots}>
            {free.length === 0 && <Text variant="muted">{t.noSessions}</Text>}
            {free.map((slot) => {
              const active = slot.id === chosenId;
              return (
                <PressScale
                  key={slot.id}
                  accessibilityRole="button"
                  accessibilityState={{ selected: active }}
                  onPress={() => setChosenId(slot.id)}
                  style={[styles.slot, active && styles.active]}
                >
                  <Text style={[styles.time, active && styles.activeTime]}>{time(slot.start)}</Text>
                </PressScale>
              );
            })}
          </View>
          {chosen && (
            <FadeIn key={chosen.id}>
              <Button
                title={`${t.confirmBooking} · ${time(chosen.start)}`}
                disabled={busy}
                onPress={() => onChoose(chosen.id, chosen.start)}
              />
            </FadeIn>
          )}
        </>
      )}
    </Card>
  );
}

const styles = StyleSheet.create({
  header: { flexDirection: "row", justifyContent: "space-between", alignItems: "center", gap: spacing.small },
  slots: { flexDirection: "row", flexWrap: "wrap", gap: spacing.small },
  slot: { borderRadius: radius.medium, backgroundColor: colors.tint, paddingHorizontal: spacing.large, paddingVertical: spacing.medium },
  active: { backgroundColor: colors.primary },
  time: { color: colors.primary, fontWeight: "700" },
  activeTime: { color: colors.surface },
});
