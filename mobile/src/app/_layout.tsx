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

// Signed-out visitors can only reach the welcome, sign-in and registration screens.
function Navigation() {
  const { signedIn } = useSession();
  const { t, direction } = useLanguage();
  if (signedIn === null) return null;
  return (
    <LocaleProvider direction={direction}>
      <View style={{ flex: 1, direction, backgroundColor: colors.background }}>
        <StatusBar style="dark" />
        <Stack
          screenOptions={{
            animation: direction === "rtl" ? "slide_from_left" : "slide_from_right",
            headerTintColor: colors.primary,
            headerShadowVisible: false,
            headerStyle: { backgroundColor: colors.background },
            headerTitleStyle: { color: colors.text, fontWeight: "800" },
            contentStyle: { backgroundColor: colors.background },
          }}
        >
          <Stack.Protected guard={signedIn}>
            <Stack.Screen name="(tabs)" options={{ headerShown: false, animation: "fade" }} />
            <Stack.Screen name="book/[doctorId]" options={{ title: t.booking, animation: "slide_from_bottom" }} />
            <Stack.Screen name="appointment/[id]" options={{ title: t.appointment }} />
            <Stack.Screen name="records" options={{ title: t.records }} />
            <Stack.Screen name="notifications" options={{ title: t.notifications }} />
            <Stack.Screen name="payments" options={{ title: t.payments }} />
          </Stack.Protected>
          <Stack.Protected guard={!signedIn}>
            <Stack.Screen name="welcome" options={{ headerShown: false, animation: "fade" }} />
            <Stack.Screen name="sign-in" options={{ title: "" }} />
            <Stack.Screen name="register" options={{ title: "" }} />
          </Stack.Protected>
        </Stack>
      </View>
    </LocaleProvider>
  );
}
