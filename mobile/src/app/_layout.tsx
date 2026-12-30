import { LocaleProvider, Stack } from "expo-router";
import { StatusBar } from "expo-status-bar";
import { View } from "react-native";
import { colors } from "../components/theme";
import { LiveProvider } from "../features/live/LiveContext";
import { SessionProvider, useSession } from "../features/session/SessionContext";
import { LanguageProvider, useLanguage } from "../i18n/LanguageContext";

export default function RootLayout() {
  return (
    <LanguageProvider>
      <SessionProvider>
        <LiveProvider>
          <Navigation />
        </LiveProvider>
      </SessionProvider>
    </LanguageProvider>
  );
}

// Signed-out visitors can only reach sign-in and registration.
function Navigation() {
  const { signedIn } = useSession();
  const { t, direction } = useLanguage();
  if (signedIn === null) return null;
  return (
    <LocaleProvider direction={direction}>
      <View style={{ flex: 1, direction }}>
        <StatusBar style="dark" />
        <Stack screenOptions={{ headerTintColor: colors.primary }}>
          <Stack.Protected guard={signedIn}>
            <Stack.Screen name="(tabs)" options={{ headerShown: false }} />
            <Stack.Screen name="book/[doctorId]" options={{ title: t.booking }} />
            <Stack.Screen name="appointment/[id]" options={{ title: t.appointment }} />
            <Stack.Screen name="payments" options={{ title: t.payments }} />
            <Stack.Screen name="assistant" options={{ title: t.assistant }} />
          </Stack.Protected>
          <Stack.Protected guard={!signedIn}>
            <Stack.Screen name="sign-in" options={{ title: t.signIn }} />
            <Stack.Screen name="register" options={{ title: t.createAccount }} />
          </Stack.Protected>
        </Stack>
      </View>
    </LocaleProvider>
  );
}
