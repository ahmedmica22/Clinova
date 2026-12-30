import { useRouter } from "expo-router";
import { StyleSheet } from "react-native";
import { Bubble } from "../components/Bubble";
import { Button } from "../components/Button";
import { Card } from "../components/Card";
import { FadeIn } from "../components/motion";
import { Screen } from "../components/Screen";
import { Text } from "../components/Text";
import { spacing } from "../components/theme";
import type { ThemeColors } from "../components/theme";
import { useThemeStyles } from "../components/ThemeContext";
import { useLanguage } from "../i18n/LanguageContext";

export default function Welcome() {
  const styles = useThemeStyles(makeStyles);
  const { t, language, setLanguage } = useLanguage();
  const router = useRouter();
  return (
    <Screen noHeader>
      <FadeIn>
        <Text style={styles.brand}>Clinova</Text>
        <Text variant="muted">{t.patientApp}</Text>
      </FadeIn>
      <Card tone="tint" order={1}>
        <Bubble size={180} color="rgba(8,127,140,0.12)" position={{ top: -50, end: -50 }} />
        <Bubble size={90} color="rgba(8,127,140,0.09)" position={{ bottom: -20, end: 90 }} duration={2800} />
        <Text style={styles.headline}>{t.findCare}</Text>
        <Text variant="heading">{t.bookConfidence}</Text>
        <Text variant="muted" style={styles.intro}>
          {t.welcomeText}
        </Text>
      </Card>
      <FadeIn order={2}>
        <Text variant="title">{t.careFits}</Text>
      </FadeIn>
      <FadeIn order={3} style={styles.actions}>
        <Button title={t.createAccount} onPress={() => router.push("/register")} />
        <Button title={t.signIn} variant="outlined" onPress={() => router.push("/sign-in")} />
        <Button title={language === "ar" ? "English" : "العربية"} variant="outlined" onPress={() => setLanguage(language === "ar" ? "en" : "ar")} />
      </FadeIn>
    </Screen>
  );
}

const makeStyles = (colors: ThemeColors) => StyleSheet.create({
  brand: { color: colors.primary, fontSize: 30, lineHeight: 38, fontWeight: "800" },
  headline: { color: colors.primary, fontSize: 40, lineHeight: 50, fontWeight: "800", marginTop: spacing.xlarge },
  intro: { marginBottom: spacing.xlarge },
  actions: { gap: spacing.medium, marginTop: spacing.xlarge },
});
