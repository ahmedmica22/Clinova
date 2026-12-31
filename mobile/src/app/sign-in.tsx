import { useRouter } from "expo-router";
import { useState } from "react";
import { ApiError } from "../api/ApiError";
import { ActionMessage } from "../components/ActionMessage";
import { Button } from "../components/Button";
import { Card } from "../components/Card";
import { Field } from "../components/Field";
import { IconBadge } from "../components/IconBadge";
import { FadeIn } from "../components/motion";
import { Screen } from "../components/Screen";
import { Text } from "../components/Text";
import { useAction } from "../components/useAction";
import { useSession } from "../features/session/SessionContext";
import { useLanguage } from "../i18n/LanguageContext";

export default function SignIn() {
  const { signIn } = useSession();
  const { t } = useLanguage();
  const router = useRouter();
  const action = useAction();
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");

  const submit = () =>
    action.run(() =>
      signIn(email.trim(), password).catch((error) => {
        // One message for every refused sign-in, so accounts cannot be discovered.
        throw error instanceof ApiError && error.status === 401 ? new ApiError(401, t.wrongSignIn) : error;
      }),
    );

  return (
    <Screen>
      <FadeIn>
        <IconBadge icon="account-circle-outline" tone="brand" size={64} />
        <Text variant="heading">{t.welcomeBack}</Text>
        <Text variant="muted">{t.signInTo}</Text>
      </FadeIn>
      <Card order={1}>
        <Field label={t.email} icon="email-outline" value={email} onChangeText={setEmail} keyboardType="email-address" autoComplete="email" />
        <Field label={t.password} icon="lock-outline" value={password} onChangeText={setPassword} secureTextEntry autoComplete="current-password" />
        <ActionMessage message={action.message} />
        <Button title={t.signIn} icon="login" busy={action.busy} onPress={submit} disabled={!email || !password} />
      </Card>
      <Button title={t.createAccount} variant="outlined" onPress={() => router.push("/register")} />
    </Screen>
  );
}
