import { MaterialCommunityIcons } from "@expo/vector-icons";
import { useState } from "react";
import { Pressable, StyleSheet, View } from "react-native";
import type { Doctor } from "../../api/types";
import { Card } from "../../components/Card";
import { Text } from "../../components/Text";
import { useTheme } from "../../components/ThemeContext";
import { useLanguage } from "../../i18n/LanguageContext";

// A section that folds away.
export function DoctorAbout({ doctor }: { doctor: Doctor }) {
  const { colors } = useTheme();
  const { t } = useLanguage();
  const [open, setOpen] = useState(true);
  return (
    <Card>
      <Pressable accessibilityRole="button" accessibilityState={{ expanded: open }} onPress={() => setOpen(!open)}>
        <View style={styles.header}>
          <Text variant="title">{t.aboutDoctor}</Text>
          <MaterialCommunityIcons name={open ? "chevron-up" : "chevron-down"} size={24} color={colors.primary} />
        </View>
      </Pressable>
      {open && (
        <>
          {doctor.biography ? <Text>{doctor.biography}</Text> : null}
          <Text variant="muted">{`${doctor.qualifications} · ${t.experience}: ${doctor.yearsOfExperience}`}</Text>
        </>
      )}
    </Card>
  );
}

const styles = StyleSheet.create({
  header: { flexDirection: "row", justifyContent: "space-between", alignItems: "center" },
});
