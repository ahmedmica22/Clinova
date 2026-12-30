import { StyleSheet, View } from "react-native";
import { doctorPhoto } from "../../api/config";
import type { MedicalRecord } from "../../api/types";
import { Avatar } from "../../components/Avatar";
import { Button } from "../../components/Button";
import { Card } from "../../components/Card";
import { Text } from "../../components/Text";
import { spacing } from "../../components/theme";
import { day } from "../../format";
import { useLanguage } from "../../i18n/LanguageContext";
import { printPrescription } from "./printPrescription";

export function RecordCard({ record, order }: { record: MedicalRecord; order: number }) {
  const { t, direction } = useLanguage();
  const details = [
    [t.summary, record.patientSummary],
    [t.symptoms, record.symptoms],
    [t.diagnosis, record.diagnosis],
    [t.clinicalNotes, record.clinicalNotes],
    [t.treatmentPlan, record.treatmentPlan],
    [t.followUpAdvice, record.followUpRecommendations],
  ] as const;
  return (
    <Card order={order}>
      <View style={styles.header}>
        <Avatar name={record.doctor} photo={doctorPhoto(record.doctorId)} />
        <View>
          <Text variant="title">{record.doctor}</Text>
          <Text variant="muted">{day(record.visitDate)}</Text>
        </View>
      </View>
      {details.map(([label, value]) =>
        value ? (
          <View key={label}>
            <Text variant="muted">{label}</Text>
            <Text>{value}</Text>
          </View>
        ) : null,
      )}
      {record.prescriptions.map((prescription) => (
        <Card key={prescription.id} tone="tint">
          <Text variant="title">{t.prescription}</Text>
          {prescription.items.map((item, index) => (
            <Text key={index}>{`• ${item.medicationName} · ${item.dosage} · ${item.frequency} · ${item.duration}`}</Text>
          ))}
          {prescription.generalInstructions ? <Text variant="muted">{prescription.generalInstructions}</Text> : null}
          <Button
            title={t.print}
            variant="outlined"
            // Closing the print dialog rejects the promise; there is nothing to report.
            onPress={() => printPrescription(record, prescription, t.prescription, direction).catch(() => undefined)}
          />
        </Card>
      ))}
    </Card>
  );
}

const styles = StyleSheet.create({
  header: { flexDirection: "row", alignItems: "center", gap: spacing.medium },
});
