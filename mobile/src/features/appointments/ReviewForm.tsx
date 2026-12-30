import { useState } from "react";
import { ActionMessage } from "../../components/ActionMessage";
import { Button } from "../../components/Button";
import { Card } from "../../components/Card";
import { Chips } from "../../components/Chips";
import { Field } from "../../components/Field";
import { Text } from "../../components/Text";
import { useAction } from "../../components/useAction";
import { useLanguage } from "../../i18n/LanguageContext";
import { useSession } from "../session/SessionContext";

export function ReviewForm({ appointmentId, onSent }: { appointmentId: number; onSent: () => void }) {
  const { api } = useSession();
  const { t } = useLanguage();
  const action = useAction();
  const [rating, setRating] = useState(5);
  const [comment, setComment] = useState("");

  async function send() {
    const sent = await action.run(() =>
      api.post(`/api/patient/reviews/appointments/${appointmentId}`, { rating, comment: comment.trim() || null }),
    );
    if (sent) onSent();
  }

  return (
    <Card>
      <Text variant="title">{t.review}</Text>
      <Chips selected={rating} onSelect={setRating} options={[1, 2, 3, 4, 5].map((value) => ({ value, label: `${value} ★` }))} />
      <Field label={t.comment} value={comment} onChangeText={setComment} multiline autoCapitalize="sentences" />
      <ActionMessage message={action.message} />
      <Button title={t.sendReview} disabled={action.busy} onPress={send} />
    </Card>
  );
}
