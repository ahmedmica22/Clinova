import { useState } from "react";
import { useRouter } from "expo-router";
import { ActivityIndicator, StyleSheet, View } from "react-native";
import { Gender } from "../api/types";
import { ActionMessage } from "../components/ActionMessage";
import { Button } from "../components/Button";
import { Card } from "../components/Card";
import { Chips } from "../components/Chips";
import { DateField } from "../components/DateField";
import { Field } from "../components/Field";
import { FadeIn } from "../components/motion";
import { Screen } from "../components/Screen";
import { Text } from "../components/Text";
import { useAction } from "../components/useAction";
import { isStrongPassword } from "../features/session/passwordRules";
import { useSession } from "../features/session/SessionContext";
import { useLanguage } from "../i18n/LanguageContext";
import { spacing } from "../components/theme";
import type { ThemeColors } from "../components/theme";
import { useTheme, useThemeStyles } from "../components/ThemeContext";

export default function Register() {
  const { colors } = useTheme();
  const styles = useThemeStyles(makeStyles);
  const { api } = useSession();
  const { t } = useLanguage();
  const router = useRouter();
  const action = useAction();
  const [form, setForm] = useState({ email: "", password: "", firstName: "", lastName: "", dateOfBirth: "" });
  const [gender, setGender] = useState<number>(Gender.PreferNotToSay);
  const set = (name: keyof typeof form) => (value: string) => setForm({ ...form, [name]: value });
  const [validation, setValidation] = useState("");
  const [created, setCreated] = useState(false);

  const submit = async () => {
    const email = form.email.trim();
    const date = new Date(`${form.dateOfBirth}T00:00:00Z`);
    const validDate = /^\d{4}-\d{2}-\d{2}$/.test(form.dateOfBirth) &&
      !Number.isNaN(date.getTime()) && date.toISOString().slice(0, 10) === form.dateOfBirth &&
      date.getTime() < Date.now();
    const error = Object.values(form).some(value => !value.trim()) ? t.requiredFields
      : !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email) ? t.invalidEmail
      : !isStrongPassword(form.password) ? t.passwordHint
      : !validDate ? t.invalidBirthDate : "";
    setValidation(error);
    if (error) return;
    if (await action.run(() => api.post("/api/patient/account/register", { ...form, email, gender }))) {
      setCreated(true);
    }
  };

  if (created) return (
    <Screen>
      <Card>
        <Text variant="heading">{t.createAccount}</Text>
        <ActionMessage message={{ text: t.registered, failed: false }} />
        <Button title={t.signIn} onPress={() => router.replace("/sign-in")} />
      </Card>
    </Screen>
  );

  return (
    <Screen>
      <FadeIn>
        <Text variant="heading">{t.createAccount}</Text>
        <Text variant="muted">{t.patientRegistration}</Text>
      </FadeIn>
      <Card order={1}>
        <Text variant="title">{t.accountDetails}</Text>
        <View style={styles.row}>
          <View style={styles.column}>
            <Field label={t.firstName} value={form.firstName} onChangeText={set("firstName")} autoCapitalize="words" autoComplete="given-name" />
          </View>
          <View style={styles.column}>
            <Field label={t.lastName} value={form.lastName} onChangeText={set("lastName")} autoCapitalize="words" autoComplete="family-name" />
          </View>
        </View>
        <DateField label={t.birthDate} value={form.dateOfBirth} onChange={set("dateOfBirth")} />
        <View style={styles.choice}>
          <Text style={styles.choiceLabel}>{t.gender}</Text>
          <Chips
            selected={gender}
            onSelect={setGender}
            options={[
              { value: Gender.Female, label: t.female },
              { value: Gender.Male, label: t.male },
              { value: Gender.PreferNotToSay, label: t.preferNotToSay },
            ]}
          />
        </View>
      </Card>
      <Card order={2}>
        <Text variant="title">{t.loginDetails}</Text>
        <Field label={t.email} icon="email-outline" value={form.email} onChangeText={set("email")} keyboardType="email-address" autoComplete="email" />
        <Field
          label={t.password}
          icon="lock-outline"
          value={form.password}
          onChangeText={set("password")}
          secureTextEntry
          autoComplete="new-password"
          hint={t.passwordHint}
          hintMet={isStrongPassword(form.password)}
        />
      </Card>
      <ActionMessage message={validation ? { text: validation, failed: true } : action.message} />
      {action.busy && <ActivityIndicator color={colors.primary} accessibilityLabel={t.loading} />}
      <Button title={action.busy ? t.loading : t.register} onPress={submit} disabled={action.busy} />
    </Screen>
  );
}

const makeStyles = (colors: ThemeColors) => StyleSheet.create({
  row: { flexDirection: "row", gap: spacing.medium },
  column: { flex: 1 },
  choice: { gap: 6 },
  choiceLabel: { color: colors.text, fontSize: 13, fontWeight: "600" },
});
