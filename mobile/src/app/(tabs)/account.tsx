import { useRouter } from "expo-router";
import { StyleSheet, View } from "react-native";
import { LiveTopic, type AccountProfile, type NotificationPage } from "../../api/types";
import { Avatar } from "../../components/Avatar";
import { Button } from "../../components/Button";
import { Card } from "../../components/Card";
import { Chips } from "../../components/Chips";
import { Loadable } from "../../components/Loadable";
import { Screen } from "../../components/Screen";
import { Text } from "../../components/Text";
import { spacing } from "../../components/theme";
import { useLoad } from "../../components/useLoad";
import { MenuRow } from "../../features/account/MenuRow";
import { PasswordForm } from "../../features/account/PasswordForm";
import { ProfileForm } from "../../features/account/ProfileForm";
import { useSession } from "../../features/session/SessionContext";
import { useLanguage, type Language } from "../../i18n/LanguageContext";

export default function Account() {
  const { api, signOut } = useSession();
  const { t, language, setLanguage } = useLanguage();
  const router = useRouter();
  const profile = useLoad("profile", () => api.get<AccountProfile>("/api/patient/account/profile"));
  const notices = useLoad("unread", () => api.get<NotificationPage>("/api/patient/notifications"), [LiveTopic.Notification]);
  return (
    <Screen>
      <Loadable load={profile}>
        {(data) => (
          <>
            <Card tone="tint">
              <View style={styles.header}>
                <Avatar name={`${data.firstName} ${data.lastName}`} size={60} />
                <View style={styles.name}>
                  <Text variant="title">{`${data.firstName} ${data.lastName}`}</Text>
                  <Text variant="muted">{data.email}</Text>
                </View>
              </View>
            </Card>
            <MenuRow title={t.records} onPress={() => router.push("/records")} />
            <MenuRow title={t.payments} onPress={() => router.push("/payments")} />
            <MenuRow title={t.notifications} badge={notices.data?.unread} onPress={() => router.push("/notifications")} />
            <ProfileForm profile={data} />
            <PasswordForm email={data.email ?? ""} />
          </>
        )}
      </Loadable>
      <Text variant="muted">{t.language}</Text>
      <Chips<Language>
        stretch
        selected={language}
        onSelect={setLanguage}
        options={[
          { value: "ar", label: "العربية" },
          { value: "en", label: "English" },
        ]}
      />
      <Button title={t.signOut} variant="danger" onPress={signOut} />
    </Screen>
  );
}

const styles = StyleSheet.create({
  header: { flexDirection: "row", alignItems: "center", gap: spacing.medium },
  name: { flex: 1 },
});
