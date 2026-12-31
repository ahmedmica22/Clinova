import { useState } from "react";
import { ActionMessage } from "../../components/ActionMessage";
import { Button } from "../../components/Button";
import { Card } from "../../components/Card";
import { Field } from "../../components/Field";
import { Text } from "../../components/Text";
import { useAction } from "../../components/useAction";
import { useLanguage } from "../../i18n/LanguageContext";
import { useSession } from "../session/SessionContext";

export function PasswordForm({ email }: { email: string }) {
  const { api, signIn } = useSession();
  const { t } = useLanguage();
  const action = useAction();
  const [currentPassword, setCurrent] = useState("");
  const [newPassword, setNew] = useState("");

  // Changing the password ends every token, so the app signs in again with the new one.
  async function change() {
    await api.post("/api/patient/account/change-password", { currentPassword, newPassword });
    await signIn(email, newPassword);
    setCurrent("");
    setNew("");
  }

  return (
    <Card order={6}>
      <Text variant="title">{t.changePassword}</Text>
      <Field label={t.currentPassword} icon="lock-outline" value={currentPassword} onChangeText={setCurrent} secureTextEntry />
      <Field label={t.newPassword} icon="lock-outline" value={newPassword} onChangeText={setNew} secureTextEntry />
      <ActionMessage message={action.message} />
      <Button
        title={t.changePassword}
        icon="lock-reset"
        variant="outlined"
        busy={action.busy}
        disabled={!currentPassword || !newPassword}
        onPress={() => action.run(change, t.saved)}
      />
    </Card>
  );
}
