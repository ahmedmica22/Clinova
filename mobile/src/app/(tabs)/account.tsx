import { useRouter } from "expo-router";
import { StyleSheet, Switch, View } from "react-native";
import { useTheme } from "../../components/ThemeContext";
import { Button } from "../../components/Button";
import { Card } from "../../components/Card";
import { IconBadge } from "../../components/IconBadge";
import { Loadable } from "../../components/Loadable";
import { Screen } from "../../components/Screen";
import { Segmented } from "../../components/Segmented";
import { Text } from "../../components/Text";
import { spacing } from "../../components/theme";
import { MenuRow } from "../../features/account/MenuRow";
import { PasswordForm } from "../../features/account/PasswordForm";
import { ProfileHeader } from "../../features/account/ProfileHeader";
import { ProfileForm } from "../../features/account/ProfileForm";
import { useProfile } from "../../features/account/useProfile";
import { useUnreadNotices } from "../../features/notifications/useUnreadNotices";
import { useSession } from "../../features/session/SessionContext";
import { useLanguage, type Language } from "../../i18n/LanguageContext";

export default function Account() {
  const { dark, setDark, colors } = useTheme();
  const { signOut } = useSession();
  const { t, language, setLanguage } = useLanguage();
  const router = useRouter();
  const profile = useProfile();
  const notices = useUnreadNotices();
  return (
    <Screen>
      <Loadable load={profile}>
        {(data) => (
          <>
            <ProfileHeader profile={data} />
            <MenuRow icon="folder-heart-outline" title={t.records} order={1} onPress={() => router.push("/records")} />
            <MenuRow icon="credit-card-outline" title={t.payments} order={2} onPress={() => router.push("/payments")} />
            <MenuRow icon="bell-outline" title={t.notifications} order={3} badge={notices.data?.unread}
              onPress={() => router.push("/notifications")} />
            <ProfileForm profile={data} />
            <PasswordForm email={data.email ?? ""} />
          </>
        )}
      </Loadable>
      <Card order={4}>
        <View style={styles.setting}>
          <IconBadge icon={dark ? "weather-night" : "white-balance-sunny"} />
          <Text variant="title" style={styles.name}>{t.darkMode}</Text>
          <Switch accessibilityLabel={t.darkMode} value={dark} onValueChange={setDark}
            trackColor={{ false: colors.border, true: colors.primaryFill }} />
        </View>
        <View style={styles.setting}>
          <IconBadge icon="translate" />
          <Text variant="title" style={styles.name}>{t.language}</Text>
        </View>
        <Segmented<Language>
          selected={language}
          onSelect={setLanguage}
          options={[
            { value: "ar", label: "العربية" },
            { value: "en", label: "English" },
          ]}
        />
      </Card>
      <Button title={t.signOut} icon="logout" variant="danger" onPress={signOut} />
    </Screen>
  );
}

const styles = StyleSheet.create({
  setting: { flexDirection: "row", alignItems: "center", gap: spacing.medium },
  name: { flex: 1 },
});
