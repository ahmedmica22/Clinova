import { useRouter } from "expo-router";
import type { AccountProfile } from "../../api/types";
import { Button } from "../../components/Button";
import { Chips } from "../../components/Chips";
import { Loadable } from "../../components/Loadable";
import { Screen } from "../../components/Screen";
import { Text } from "../../components/Text";
import { useLoad } from "../../components/useLoad";
import { PasswordForm } from "../../features/account/PasswordForm";
import { ProfileForm } from "../../features/account/ProfileForm";
import { useSession } from "../../features/session/SessionContext";
import { useLanguage, type Language } from "../../i18n/LanguageContext";

export default function Account() {
  const { api, signOut } = useSession();
  const { t, language, setLanguage } = useLanguage();
  const router = useRouter();
  const profile = useLoad("profile", () => api.get<AccountProfile>("/api/patient/account/profile"));
  return (
    <Screen>
      <Loadable load={profile}>
        {(data) => (
          <>
            <ProfileForm profile={data} />
            <PasswordForm email={data.email ?? ""} />
          </>
        )}
      </Loadable>
      <Text variant="muted">{t.language}</Text>
      <Chips<Language>
        selected={language}
        onSelect={setLanguage}
        options={[
          { value: "ar", label: "العربية" },
          { value: "en", label: "English" },
        ]}
      />
      <Button title={t.payments} variant="outlined" onPress={() => router.push("/payments")} />
      <Button title={t.assistant} variant="outlined" onPress={() => router.push("/assistant")} />
      <Button title={t.signOut} variant="danger" onPress={signOut} />
    </Screen>
  );
}
