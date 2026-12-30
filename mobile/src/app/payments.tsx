import { LiveTopic, TransactionStatus, type Payment } from "../api/types";
import { Card } from "../components/Card";
import { Loadable } from "../components/Loadable";
import { Pill } from "../components/Pill";
import { Row } from "../components/Row";
import { Screen } from "../components/Screen";
import { Text } from "../components/Text";
import { useLoad } from "../components/useLoad";
import { useSession } from "../features/session/SessionContext";
import { day } from "../format";
import { useLanguage } from "../i18n/LanguageContext";

export default function Payments() {
  const { api } = useSession();
  const { t } = useLanguage();
  const payments = useLoad("payments", () => api.get<Payment[]>("/api/patient/payments"), [LiveTopic.Payment]);
  return (
    <Screen onRefresh={payments.reload} refreshing={payments.loading}>
      <Loadable load={payments}>
        {(list) => (
          <>
            {list.map((payment, index) => (
              <Card key={payment.id} order={index}>
                <Row label={day(payment.createdAt)}>{`${payment.amount} ${t.currency}`}</Row>
                <Pill
                  label={t.transactions[payment.status]}
                  tone={payment.status === TransactionStatus.Succeeded ? "success" : "danger"}
                />
                {payment.isSimulated && <Text variant="muted">{t.payDemoNote}</Text>}
              </Card>
            ))}
          </>
        )}
      </Loadable>
    </Screen>
  );
}
