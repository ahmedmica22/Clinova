import { ApiError } from "../../api/ApiError";
import { TransactionStatus, type Payment } from "../../api/types";
import { useIdempotencyKeys } from "../../api/useIdempotencyKeys";
import { ActionMessage } from "../../components/ActionMessage";
import { Button } from "../../components/Button";
import { Card } from "../../components/Card";
import { Text } from "../../components/Text";
import { useAction } from "../../components/useAction";
import { useLanguage } from "../../i18n/LanguageContext";
import { useSession } from "../session/SessionContext";

// The server accepts only these mock tokens; no card data exists anywhere.
export function DemoPayment({ appointmentId, onPaid }: { appointmentId: number; onPaid: () => void }) {
  const { api } = useSession();
  const { t } = useLanguage();
  const action = useAction();
  const keys = useIdempotencyKeys();

  async function pay(cardToken: "mock-approved" | "mock-declined") {
    await action.run(async () => {
      const payment = await api.post<Payment>(`/api/patient/payments/appointments/${appointmentId}`, {
        cardToken,
        idempotencyKey: keys.keyFor(cardToken),
      });
      keys.finished(cardToken);
      if (payment.status !== TransactionStatus.Succeeded) throw new ApiError(402, t.paymentDeclined);
      onPaid();
    }, t.paymentDone);
  }

  return (
    <Card>
      <Text variant="title">{t.payDemo}</Text>
      <Text variant="muted">{t.payDemoNote}</Text>
      <Button title={t.approvePayment} disabled={action.busy} onPress={() => pay("mock-approved")} />
      <Button title={t.declinePayment} variant="outlined" disabled={action.busy} onPress={() => pay("mock-declined")} />
      <ActionMessage message={action.message} />
    </Card>
  );
}
