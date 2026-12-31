import { useState } from "react";
import { ActionMessage } from "../../components/ActionMessage";
import { Button } from "../../components/Button";
import { Card } from "../../components/Card";
import { Field } from "../../components/Field";
import { StarPicker } from "../../components/StarPicker";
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
    <Card order={1}>
      <Text variant="title">{t.review}</Text>
      <StarPicker value={rating} onChange={setRating} />
      <Field label={t.comment} value={comment} onChangeText={setComment} multiline autoCapitalize="sentences" />
      <ActionMessage message={action.message} />
      <Button title={t.sendReview} icon="send-outline" busy={action.busy} onPress={send} />
    </Card>
  );
}
