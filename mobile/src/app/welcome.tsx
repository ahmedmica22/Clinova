import { useRouter } from "expo-router";
import { MaterialCommunityIcons } from "@expo/vector-icons";
import { Animated, Image, StyleSheet, View } from "react-native";
import { Bubble } from "../components/Bubble";
import { Button } from "../components/Button";
import { Card } from "../components/Card";
import { IconBadge } from "../components/IconBadge";
import type { IconName } from "../components/icons";
import { FadeIn, PressScale, useLoop } from "../components/motion";
import { Screen } from "../components/Screen";
import { Text } from "../components/Text";
import { radius, spacing } from "../components/theme";
import type { ThemeColors } from "../components/theme";
import { useTheme, useThemeStyles } from "../components/ThemeContext";
import { useLanguage } from "../i18n/LanguageContext";

export default function Welcome() {
  const { colors } = useTheme();
  const styles = useThemeStyles(makeStyles);
  const { t, language, setLanguage } = useLanguage();
  const router = useRouter();
  const features: { icon: IconName; label: string }[] = [
    { icon: "stethoscope", label: t.findDoctor },
    { icon: "calendar-check", label: t.chooseAppointment },
    { icon: "folder-heart-outline", label: t.records },
  ];
  return (
    <Screen noHeader>
      <FadeIn style={styles.top}>
        <Image source={require("../../assets/icon.png")} style={styles.logo} accessible={false} />
        <View style={styles.brandText}>
          <Text style={styles.brand}>Clinova</Text>
          <Text variant="muted">{t.patientApp}</Text>
        </View>
        <PressScale accessibilityRole="button" style={styles.language}
          onPress={() => setLanguage(language === "ar" ? "en" : "ar")}>
          <MaterialCommunityIcons name="translate" size={18} color={colors.primary} />
          <Text style={styles.languageText}>{language === "ar" ? "English" : "العربية"}</Text>
        </PressScale>
      </FadeIn>

      <Card tone="primary" order={1}>
        <Bubble size={200} color="rgba(255,255,255,0.10)" position={{ top: -70, end: -60 }} />
        <Bubble size={100} color="rgba(255,255,255,0.08)" position={{ bottom: -30, end: 80 }} duration={2800} />
        <FloatingIcons />
        <Text style={styles.headline}>{t.findCare}</Text>
        <Text variant="heading" style={styles.strong}>{t.bookConfidence}</Text>
        <Text style={styles.soft}>{t.welcomeText}</Text>
      </Card>

      {features.map((feature, index) => (
        <FadeIn key={feature.icon} order={index + 2} style={styles.feature}>
          <IconBadge icon={feature.icon} />
          <Text variant="title" style={styles.brandText}>{feature.label}</Text>
        </FadeIn>
      ))}

      <FadeIn order={5} style={styles.actions}>
        <Button title={t.createAccount} icon="account-plus-outline" onPress={() => router.push("/register")} />
        <Button title={t.signIn} variant="outlined" onPress={() => router.push("/sign-in")} />
      </FadeIn>
    </Screen>
  );
}

// Three badges bobbing at their own pace, to give the first screen some life.
function FloatingIcons() {
  return (
    <View style={floating.row}>
      <Floating icon="heart-pulse" duration={1700} />
      <Floating icon="calendar-heart" duration={2300} lift={16} />
      <Floating icon="shield-check-outline" duration={2000} />
    </View>
  );
}

function Floating({ icon, duration, lift = 10 }: { icon: IconName; duration: number; lift?: number }) {
  const float = useLoop(duration);
  const translateY = float.interpolate({ inputRange: [0, 1], outputRange: [0, -lift] });
  return (
    <Animated.View style={[floating.badge, { transform: [{ translateY }] }]}>
      <MaterialCommunityIcons name={icon} size={30} color="#FFFFFF" />
    </Animated.View>
  );
}

const floating = StyleSheet.create({
  row: { flexDirection: "row", gap: spacing.medium, paddingTop: spacing.xlarge, paddingBottom: spacing.small },
  badge: {
    width: 58,
    height: 58,
    borderRadius: 18,
    alignItems: "center",
    justifyContent: "center",
    backgroundColor: "rgba(255,255,255,0.18)",
  },
});

const makeStyles = (colors: ThemeColors) => StyleSheet.create({
  top: { flexDirection: "row", alignItems: "center", gap: spacing.medium },
  logo: { width: 48, height: 48, borderRadius: radius.medium },
  brandText: { flex: 1 },
  brand: { color: colors.primary, fontSize: 26, lineHeight: 32, fontWeight: "800" },
  language: {
    flexDirection: "row",
    alignItems: "center",
    gap: 6,
    minHeight: 40,
    paddingHorizontal: spacing.medium,
    borderRadius: radius.pill,
    backgroundColor: colors.tint,
  },
  languageText: { color: colors.primary, fontWeight: "700" },
  headline: { color: colors.onPrimary, fontSize: 40, lineHeight: 50, fontWeight: "800" },
  strong: { color: colors.onPrimary },
  soft: { color: "rgba(255,255,255,0.88)", marginBottom: spacing.medium },
  feature: { flexDirection: "row", alignItems: "center", gap: spacing.medium },
  actions: { gap: spacing.medium, marginTop: spacing.medium },
});
