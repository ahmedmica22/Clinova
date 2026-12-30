import { StyleSheet, View } from "react-native";
import type { Doctor } from "../../api/types";
import { Card } from "../../components/Card";
import { IconLine } from "../../components/IconLine";
import { Pill } from "../../components/Pill";
import { Text } from "../../components/Text";
import { spacing } from "../../components/theme";
import { useLanguage } from "../../i18n/LanguageContext";
import { DoctorPhoto } from "./DoctorPhoto";
import { RatingLine } from "./RatingLine";

// Who the doctor is, what a visit costs and where it happens.
export function DoctorProfile({ doctor }: { doctor: Doctor }) {
  const { t } = useLanguage();
  const money = (amount: number) => `${amount} ${t.currency}`;
  return (
    <>
      <Card>
        <View style={styles.header}>
          <DoctorPhoto doctor={doctor} size={88} />
          <View style={styles.name}>
            <Text variant="title">{doctor.name}</Text>
            <RatingLine doctor={doctor} />
            <Text variant="muted">{doctor.specialty}</Text>
            <Pill label={t.verified} tone="success" />
          </View>
        </View>
      </Card>
      <Card order={1}>
        <IconLine icon="cash">
          <Text>{`${t.consultationFee}: ${money(doctor.consultationFee)}`}</Text>
        </IconLine>
        <IconLine icon="cash-refund">
          <Text>{`${t.followUpFee}: ${money(doctor.followUpFee)}`}</Text>
        </IconLine>
        <IconLine icon="hospital-building">
          <Text variant="title">{doctor.clinic}</Text>
          <Text variant="muted">{`${doctor.governorate} · ${doctor.area} · ${doctor.address}`}</Text>
        </IconLine>
      </Card>
    </>
  );
}

const styles = StyleSheet.create({
  header: { flexDirection: "row", alignItems: "center", gap: spacing.medium },
  name: { flex: 1, gap: 4 },
});
