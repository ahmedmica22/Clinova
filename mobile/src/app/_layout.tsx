import { LocaleProvider, Stack } from "expo-router";
import { StatusBar } from "expo-status-bar";
import { View } from "react-native";
import { ThemeProvider, useTheme } from "../components/ThemeContext";
import { SessionProvider, useSession } from "../features/session/SessionContext";
import { LanguageProvider, useLanguage } from "../i18n/LanguageContext";

export default function RootLayout() {
  return (
    <ThemeProvider>
    <LanguageProvider>
      <SessionProvider>
        <Navigation />
      </SessionProvider>
    </LanguageProvider>
    </ThemeProvider>
  );
}

// Signed-out visitors can only reach the welcome, sign-in and registration screens.
function Navigation() {
  const { colors, dark } = useTheme();
  const { signedIn } = useSession();
  const { t, direction } = useLanguage();
  if (signedIn === null) return null;
  return (
    <LocaleProvider direction={direction}>
      <View style={{ flex: 1, direction, backgroundColor: colors.background }}>
        <StatusBar style={dark ? "light" : "dark"} />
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
            <Stack.Screen name="book/[doctorId]" options={{ title: t.doctorProfile, animation: "slide_from_bottom" }} />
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
