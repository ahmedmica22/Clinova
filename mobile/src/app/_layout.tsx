import { LocaleProvider, Stack } from "expo-router";
import { StatusBar } from "expo-status-bar";
import { ActivityIndicator, StyleSheet, View } from "react-native";
import { useReducedMotion } from "../components/reducedMotion";
import { gradients } from "../components/theme";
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
  const reduced = useReducedMotion();
  if (signedIn === null) return <Splash />;
  const slide = direction === "rtl" ? "slide_from_left" : "slide_from_right";
  const moving = <T extends string>(animation: T) => (reduced ? "none" : animation);
  return (
    <LocaleProvider direction={direction}>
      <View style={{ flex: 1, direction, backgroundColor: colors.background }}>
        <StatusBar style={dark ? "light" : "dark"} />
        <Stack
          screenOptions={{
            animation: moving(slide),
            headerTintColor: colors.primary,
            headerShadowVisible: false,
            headerStyle: { backgroundColor: colors.background },
            headerTitleStyle: { color: colors.text, fontWeight: "800" },
            contentStyle: { backgroundColor: colors.background },
          }}
        >
          <Stack.Protected guard={signedIn}>
            <Stack.Screen name="(tabs)" options={{ headerShown: false, animation: moving("fade") }} />
            <Stack.Screen name="book/[doctorId]" options={{ title: t.doctorProfile, animation: moving("slide_from_bottom") }} />
            <Stack.Screen name="appointment/[id]" options={{ title: t.appointment }} />
            <Stack.Screen name="records" options={{ title: t.records }} />
            <Stack.Screen name="notifications" options={{ title: t.notifications }} />
            <Stack.Screen name="payments" options={{ title: t.payments }} />
          </Stack.Protected>
          <Stack.Protected guard={!signedIn}>
            <Stack.Screen name="welcome" options={{ headerShown: false, animation: moving("fade") }} />
            <Stack.Screen name="sign-in" options={{ title: "" }} />
            <Stack.Screen name="register" options={{ title: "" }} />
          </Stack.Protected>
        </Stack>
      </View>
    </LocaleProvider>
  );
}

// Shown for the moment it takes to find a saved sign-in.
function Splash() {
  const { colors } = useTheme();
  return (
    <View style={[styles.splash, { backgroundColor: colors.primaryFill }]}>
      <ActivityIndicator size="large" color={colors.onPrimary} />
    </View>
  );
}

const styles = StyleSheet.create({
  splash: { flex: 1, alignItems: "center", justifyContent: "center", backgroundImage: gradients.brand },
});
