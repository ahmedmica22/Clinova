import { Tabs } from "expo-router/js-tabs";
import { useReducedMotion } from "../../components/reducedMotion";
import { useTheme } from "../../components/ThemeContext";
import { PatientTabBar } from "../../components/PatientTabBar";
import { useLanguage } from "../../i18n/LanguageContext";

export default function TabsLayout() {
  const { colors } = useTheme();
  const { t } = useLanguage();
  const reduced = useReducedMotion();
  const tabs = [
    { name: "index", title: t.home },
    { name: "explore", title: t.explore },
    { name: "appointments", title: t.bookings },
    { name: "account", title: t.profile },
  ];
  return (
    <Tabs
      tabBar={props => <PatientTabBar {...props} />}
      screenOptions={{
        animation: reduced ? "none" : "shift",
        headerShadowVisible: false,
        headerStyle: { backgroundColor: colors.background },
        headerTitleStyle: { color: colors.text, fontWeight: "800" },
        sceneStyle: { backgroundColor: colors.background },
      }}
    >
      {tabs.map((tab) => (
        <Tabs.Screen
          key={tab.name}
          name={tab.name}
          options={{
            title: tab.title,
            headerShown: tab.name !== "index" && tab.name !== "explore",
          }}
        />
      ))}
    </Tabs>
  );
}
