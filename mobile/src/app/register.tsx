import { useState } from "react";
import { Gender } from "../api/types";
import { ActionMessage } from "../components/ActionMessage";
import { Button } from "../components/Button";
import { Chips } from "../components/Chips";
import { Field } from "../components/Field";
import { Screen } from "../components/Screen";
import { Text } from "../components/Text";
import { useAction } from "../components/useAction";
import { useSession } from "../features/session/SessionContext";
import { useLanguage } from "../i18n/LanguageContext";

export default function Register() {
  const { api } = useSession();
  const { t } = useLanguage();
  const action = useAction();
  const [form, setForm] = useState({ email: "", password: "", firstName: "", lastName: "", dateOfBirth: "" });
  const [gender, setGender] = useState<number>(Gender.PreferNotToSay);
  const set = (name: keyof typeof form) => (value: string) => setForm({ ...form, [name]: value });
  const complete = Object.values(form).every(Boolean);

  const submit = () =>
    action.run(() => api.post("/api/patient/account/register", { ...form, email: form.email.trim(), gender }), t.registered);

  return (
    <Screen>
      <Text variant="heading">{t.createAccount}</Text>
      <Text variant="muted">{t.patientRegistration}</Text>
      <Field label={t.firstName} value={form.firstName} onChangeText={set("firstName")} autoCapitalize="words" />
      <Field label={t.lastName} value={form.lastName} onChangeText={set("lastName")} autoCapitalize="words" />
      <Field label={t.email} value={form.email} onChangeText={set("email")} keyboardType="email-address" autoComplete="email" />
      <Field label={t.password} value={form.password} onChangeText={set("password")} secureTextEntry autoComplete="new-password" />
      <Field label={t.birthDate} value={form.dateOfBirth} onChangeText={set("dateOfBirth")} keyboardType="numbers-and-punctuation" />
      <Text variant="muted">{t.gender}</Text>
      <Chips
        selected={gender}
        onSelect={setGender}
        options={[
          { value: Gender.Female, label: t.female },
          { value: Gender.Male, label: t.male },
          { value: Gender.PreferNotToSay, label: t.preferNotToSay },
        ]}
      />
      <ActionMessage message={action.message} />
      <Button title={t.register} onPress={submit} disabled={action.busy || !complete} />
    </Screen>
  );
}
