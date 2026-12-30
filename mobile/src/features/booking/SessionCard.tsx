import { StyleSheet, View } from "react-native";
import { BookingType, type Session } from "../../api/types";
import { Button } from "../../components/Button";
import { Card } from "../../components/Card";
import { Text } from "../../components/Text";
import { spacing } from "../../components/theme";
import { time } from "../../format";
import { useLanguage } from "../../i18n/LanguageContext";

interface Props {
  session: Session;
  busy: boolean;
  onChoose: (slotId: number | null) => void;
}

// A queue session takes a place; a fixed session takes one of its free times.
export function SessionCard({ session, busy, onChoose }: Props) {
  const { t } = useLanguage();
  const free = session.slots.filter((slot) => slot.available);
  return (
    <Card>
      <Text variant="title">{`${time(session.start)} - ${time(session.end)}`}</Text>
      {session.type === BookingType.Queue ? (
        <Button title={t.joinQueue} disabled={busy} onPress={() => onChoose(null)} />
      ) : (
        <View style={styles.slots}>
          {free.length === 0 && <Text variant="muted">{t.noSessions}</Text>}
          {free.map((slot) => (
            <Button key={slot.id} title={time(slot.start)} variant="outlined" disabled={busy} onPress={() => onChoose(slot.id)} />
          ))}
        </View>
      )}
    </Card>
  );
}

const styles = StyleSheet.create({
  slots: { flexDirection: "row", flexWrap: "wrap", gap: spacing.small },
});
