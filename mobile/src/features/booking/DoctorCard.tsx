import type { Doctor } from "../../api/types";
import { Button } from "../../components/Button";
import { Card } from "../../components/Card";
import { Text } from "../../components/Text";
import { day } from "../../format";
import { useLanguage } from "../../i18n/LanguageContext";

export function DoctorCard({ doctor, onBook }: { doctor: Doctor; onBook: () => void }) {
  const { t } = useLanguage();
  return (
    <Card>
      <Text variant="title">{doctor.name}</Text>
      <Text>{`${doctor.specialty} · ${doctor.clinic}`}</Text>
      <Text variant="muted">{`${doctor.governorate} · ${doctor.area}`}</Text>
      <Text variant="muted">{`${doctor.qualifications} · ${t.experience}: ${doctor.yearsOfExperience}`}</Text>
      {doctor.biography ? <Text variant="muted">{doctor.biography}</Text> : null}
      <Text>{`${t.consultationFee}: ${doctor.consultationFee} ${t.currency} · ${t.followUpFee}: ${doctor.followUpFee} ${t.currency}`}</Text>
      {doctor.rating !== null && <Text>{`${t.rating}: ${doctor.rating.toFixed(1)} ★`}</Text>}
      {doctor.nextAvailableDate && <Text variant="success">{`${t.nextAvailable}: ${day(doctor.nextAvailableDate)}`}</Text>}
      <Button title={t.book} onPress={onBook} />
    </Card>
  );
}
