import { useRouter } from "expo-router";
import { StyleSheet, Switch, View } from "react-native";
import { useTheme } from "../../components/ThemeContext";
import { Button } from "../../components/Button";
import { Chips } from "../../components/Chips";
import { Loadable } from "../../components/Loadable";
import { Screen } from "../../components/Screen";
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
            <MenuRow title={t.records} onPress={() => router.push("/records")} />
            <MenuRow title={t.payments} onPress={() => router.push("/payments")} />
            <MenuRow title={t.notifications} badge={notices.data?.unread} onPress={() => router.push("/notifications")} />
            <ProfileForm profile={data} />
            <PasswordForm email={data.email ?? ""} />
          </>
        )}
      </Loadable>
      <View style={[styles.appearance, { backgroundColor: colors.surface, borderColor: colors.border }]}>
        <Text variant="title">{t.darkMode}</Text>
        <Switch accessibilityLabel={t.darkMode} value={dark} onValueChange={setDark}
          trackColor={{ false: colors.border, true: colors.primaryFill }} />
      </View>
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
  appearance: { flexDirection: "row", justifyContent: "space-between", alignItems: "center",
    borderWidth: 1, borderRadius: 14, padding: spacing.medium },
});
