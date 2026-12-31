import { StyleSheet, View } from "react-native";
import { TransactionStatus, type Payment } from "../api/types";
import { Card } from "../components/Card";
import { IconBadge } from "../components/IconBadge";
import { Loadable } from "../components/Loadable";
import { Pill } from "../components/Pill";
import { Screen } from "../components/Screen";
import { Text } from "../components/Text";
import { spacing } from "../components/theme";
import { useLoad } from "../components/useLoad";
import { useSession } from "../features/session/SessionContext";
import { day } from "../format";
import { useLanguage } from "../i18n/LanguageContext";

export default function Payments() {
  const { api } = useSession();
  const { t } = useLanguage();
  const payments = useLoad("payments", () => api.get<Payment[]>("/api/patient/payments"));
  return (
    <Screen onRefresh={payments.reload} refreshing={payments.loading}>
      <Loadable load={payments} empty={{ icon: "credit-card-outline", message: t.noPayments }}>
        {(list) => (
          <>
            {list.map((payment, index) => {
              const succeeded = payment.status === TransactionStatus.Succeeded;
              return (
                <Card key={payment.id} order={index}>
                  <View style={styles.row}>
                    <IconBadge icon={succeeded ? "check-circle-outline" : "close-circle-outline"}
                      tone={succeeded ? "success" : "danger"} />
                    <View style={styles.text}>
                      <Text variant="title">{`${payment.amount} ${t.currency}`}</Text>
                      <Text variant="muted">{day(payment.createdAt)}</Text>
                    </View>
                    <Pill label={t.transactions[payment.status]} tone={succeeded ? "success" : "danger"} />
                  </View>
                  {payment.isSimulated && <Text variant="muted">{t.payDemoNote}</Text>}
                </Card>
              );
            })}
          </>
        )}
      </Loadable>
    </Screen>
  );
}

const styles = StyleSheet.create({
  row: { flexDirection: "row", alignItems: "center", gap: spacing.medium },
  text: { flex: 1 },
});
