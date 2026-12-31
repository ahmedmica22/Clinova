import { useState } from "react";
import type { AccountProfile } from "../../api/types";
import { ActionMessage } from "../../components/ActionMessage";
import { Button } from "../../components/Button";
import { Card } from "../../components/Card";
import { Field } from "../../components/Field";
import { Text } from "../../components/Text";
import { useAction } from "../../components/useAction";
import { useLanguage } from "../../i18n/LanguageContext";
import { useSession } from "../session/SessionContext";

export function ProfileForm({ profile }: { profile: AccountProfile }) {
  const { api } = useSession();
  const { t } = useLanguage();
  const action = useAction();
  const [firstName, setFirstName] = useState(profile.firstName);
  const [lastName, setLastName] = useState(profile.lastName);
  return (
    <Card order={5}>
      <Text variant="title">{t.accountDetails}</Text>
      <Field label={t.firstName} value={firstName} onChangeText={setFirstName} autoCapitalize="words" />
      <Field label={t.lastName} value={lastName} onChangeText={setLastName} autoCapitalize="words" />
      <ActionMessage message={action.message} />
      <Button
        title={t.save}
        icon="content-save-outline"
        busy={action.busy}
        disabled={!firstName || !lastName}
        onPress={() => action.run(() => api.post("/api/patient/account/profile", { firstName, lastName }), t.saved)}
      />
    </Card>
  );
}
