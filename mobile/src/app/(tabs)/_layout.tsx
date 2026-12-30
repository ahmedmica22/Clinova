import { Tabs } from "expo-router/js-tabs";
import { colors, radius } from "../../components/theme";
import { TabDot } from "../../components/TabDot";
import { useLanguage } from "../../i18n/LanguageContext";

export default function TabsLayout() {
  const { t } = useLanguage();
  const tabs = [
    { name: "index", title: t.home },
    { name: "explore", title: t.explore },
    { name: "appointments", title: t.bookings },
    { name: "assistant", title: t.assistantTab },
    { name: "account", title: t.profile },
  ];
  return (
    <Tabs
      screenOptions={{
        animation: "shift",
        headerShadowVisible: false,
        headerStyle: { backgroundColor: colors.background },
        headerTitleStyle: { color: colors.text, fontWeight: "800" },
        sceneStyle: { backgroundColor: colors.background },
        tabBarActiveTintColor: colors.primary,
        tabBarInactiveTintColor: colors.muted,
        tabBarActiveBackgroundColor: colors.tint,
        tabBarItemStyle: { borderRadius: radius.medium, marginHorizontal: 3, marginVertical: 6, overflow: "hidden" },
        tabBarStyle: { height: 72, borderTopColor: colors.border, backgroundColor: colors.surface },
        tabBarLabelStyle: { fontSize: 12, fontWeight: "700" },
      }}
    >
      {tabs.map((tab) => (
        <Tabs.Screen
          key={tab.name}
          name={tab.name}
          options={{
            title: tab.title,
            headerShown: tab.name !== "index" && tab.name !== "explore",
            tabBarIcon: ({ focused }) => <TabDot focused={focused} />,
          }}
        />
      ))}
    </Tabs>
  );
}
