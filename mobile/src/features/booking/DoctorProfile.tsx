import { StyleSheet, View } from "react-native";
import type { Doctor } from "../../api/types";
import { Avatar } from "../../components/Avatar";
import { Card } from "../../components/Card";
import { Pill } from "../../components/Pill";
import { Row } from "../../components/Row";
import { Text } from "../../components/Text";
import { spacing } from "../../components/theme";
import { useLanguage } from "../../i18n/LanguageContext";

export function DoctorProfile({ doctor }: { doctor: Doctor }) {
  const { t } = useLanguage();
  const money = (amount: number) => `${amount} ${t.currency}`;
  return (
    <>
      <Card>
        <View style={styles.header}>
          <Avatar name={doctor.name} size={64} />
          <View style={styles.name}>
            <Text variant="title">{doctor.name}</Text>
            <Text variant="muted">{doctor.specialty}</Text>
            <Pill label={t.verified} tone="success" />
          </View>
        </View>
        {doctor.rating !== null && <Row label={t.rating}>{`★ ${doctor.rating.toFixed(1)}`}</Row>}
        <Row label={t.consultationFee}>{money(doctor.consultationFee)}</Row>
        <Row label={t.followUpFee}>{money(doctor.followUpFee)}</Row>
      </Card>
      <Card order={1}>
        <Text variant="title">{doctor.clinic}</Text>
        <Text variant="muted">{`${doctor.governorate} · ${doctor.area}`}</Text>
      </Card>
      <Card order={2}>
        <Text variant="title">{t.about}</Text>
        {doctor.biography ? <Text>{doctor.biography}</Text> : null}
        <Text variant="muted">{`${doctor.qualifications} · ${t.experience}: ${doctor.yearsOfExperience}`}</Text>
      </Card>
    </>
  );
}

const styles = StyleSheet.create({
  header: { flexDirection: "row", alignItems: "center", gap: spacing.medium },
  name: { flex: 1, gap: 2 },
});
