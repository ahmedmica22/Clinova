import { MaterialCommunityIcons } from "@expo/vector-icons";
import { useState } from "react";
import { Pressable, StyleSheet, View } from "react-native";
import type { Doctor } from "../../api/types";
import { Card } from "../../components/Card";
import { FadeIn } from "../../components/motion";
import { Text } from "../../components/Text";
import { spacing } from "../../components/theme";
import { useTheme } from "../../components/ThemeContext";
import { useLanguage } from "../../i18n/LanguageContext";

// A section that folds away.
export function DoctorAbout({ doctor }: { doctor: Doctor }) {
  const { colors } = useTheme();
  const { t } = useLanguage();
  const [open, setOpen] = useState(true);
  return (
    <Card order={3}>
      <Pressable accessibilityRole="button" accessibilityState={{ expanded: open }} onPress={() => setOpen(!open)}>
        <View style={styles.header}>
          <Text variant="title">{t.aboutDoctor}</Text>
          <MaterialCommunityIcons name={open ? "chevron-up" : "chevron-down"} size={24} color={colors.primary} />
        </View>
      </Pressable>
      {open && (
        <FadeIn style={styles.body}>
          {doctor.biography ? <Text>{doctor.biography}</Text> : null}
          <Text variant="muted">{`${doctor.qualifications} · ${t.experience}: ${doctor.yearsOfExperience}`}</Text>
        </FadeIn>
      )}
    </Card>
  );
}

const styles = StyleSheet.create({
  body: { gap: spacing.medium },
  header: { flexDirection: "row", justifyContent: "space-between", alignItems: "center" },
});
