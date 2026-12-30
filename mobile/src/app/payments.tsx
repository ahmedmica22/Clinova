import { LiveTopic, type Payment } from "../api/types";
import { Card } from "../components/Card";
import { Loadable } from "../components/Loadable";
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
            {list.map((payment) => (
              <Card key={payment.id}>
                <Text variant="title">{`${payment.amount} ${t.currency}`}</Text>
                <Text>{`${day(payment.createdAt)} · ${t.transactions[payment.status]}`}</Text>
                {payment.isSimulated && <Text variant="muted">{t.payDemoNote}</Text>}
              </Card>
            ))}
          </>
        )}
      </Loadable>
    </Screen>
  );
}
