import { useState } from "react";
import { StyleSheet, View } from "react-native";
import { ApiError } from "../../api/ApiError";
import { TransactionStatus, type Payment } from "../../api/types";
import { useIdempotencyKeys } from "../../api/useIdempotencyKeys";
import { ActionMessage } from "../../components/ActionMessage";
import { Button } from "../../components/Button";
import { Card } from "../../components/Card";
import { IconBadge } from "../../components/IconBadge";
import { Text } from "../../components/Text";
import { spacing } from "../../components/theme";
import { useAction } from "../../components/useAction";
import { useLanguage } from "../../i18n/LanguageContext";
import { useSession } from "../session/SessionContext";

type Token = "mock-approved" | "mock-declined";

// The server accepts only these mock tokens; no card data exists anywhere.
export function DemoPayment({ appointmentId, onPaid }: { appointmentId: number; onPaid: () => void }) {
  const { api } = useSession();
  const { t } = useLanguage();
  const action = useAction();
  const keys = useIdempotencyKeys();
  const [sending, setSending] = useState<Token | null>(null);

  async function pay(cardToken: Token) {
    setSending(cardToken);
    await action.run(async () => {
      const payment = await api.post<Payment>(`/api/patient/payments/appointments/${appointmentId}`, {
        cardToken,
        idempotencyKey: keys.keyFor(cardToken),
      });
      keys.finished(cardToken);
      if (payment.status !== TransactionStatus.Succeeded) throw new ApiError(402, t.paymentDeclined);
      onPaid();
    }, t.paymentDone);
    setSending(null);
  }

  return (
    <Card order={1}>
      <View style={styles.header}>
        <IconBadge icon="credit-card-outline" />
        <View style={styles.text}>
          <Text variant="title">{t.payDemo}</Text>
          <Text variant="muted">{t.payDemoNote}</Text>
        </View>
      </View>
      <Button title={t.approvePayment} icon="check-circle-outline" busy={sending === "mock-approved"}
        disabled={action.busy} onPress={() => pay("mock-approved")} />
      <Button title={t.declinePayment} variant="outlined" busy={sending === "mock-declined"}
        disabled={action.busy} onPress={() => pay("mock-declined")} />
      <ActionMessage message={action.message} />
    </Card>
  );
}

const styles = StyleSheet.create({
  header: { flexDirection: "row", gap: spacing.medium },
  text: { flex: 1 },
});
