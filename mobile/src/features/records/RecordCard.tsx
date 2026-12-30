import type { MedicalRecord } from "../../api/types";
import { Button } from "../../components/Button";
import { Card } from "../../components/Card";
import { Text } from "../../components/Text";
import { day } from "../../format";
import { useLanguage } from "../../i18n/LanguageContext";
import { printPrescription } from "./printPrescription";

export function RecordCard({ record }: { record: MedicalRecord }) {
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
    <Card>
      <Text variant="title">{`${day(record.visitDate)} · ${record.doctor}`}</Text>
      {details.map(([label, value]) => (value ? <Text key={label}>{`${label}: ${value}`}</Text> : null))}
      {record.prescriptions.map((prescription) => (
        <Card key={prescription.id}>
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
