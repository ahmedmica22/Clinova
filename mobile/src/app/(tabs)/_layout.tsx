import { Tabs } from "expo-router/js-tabs";
import { LiveTopic, type NotificationPage } from "../../api/types";
import { colors } from "../../components/theme";
import { useLoad } from "../../components/useLoad";
import { useSession } from "../../features/session/SessionContext";
import { useLanguage } from "../../i18n/LanguageContext";

export default function TabsLayout() {
  const { api } = useSession();
  const { t } = useLanguage();
  const notices = useLoad("unread", () => api.get<NotificationPage>("/api/patient/notifications"), [LiveTopic.Notification]);
  const tabs = [
    { name: "index", title: t.doctors },
    { name: "appointments", title: t.appointments },
    { name: "records", title: t.records },
    { name: "notifications", title: t.notifications, badge: notices.data?.unread || undefined },
    { name: "account", title: t.account },
  ];
  return (
    <Tabs
      screenOptions={{
        tabBarActiveTintColor: colors.primary,
        tabBarIconStyle: { display: "none" },
        tabBarLabelStyle: { fontSize: 12 },
      }}
    >
      {tabs.map((tab) => (
        <Tabs.Screen key={tab.name} name={tab.name} options={{ title: tab.title, tabBarBadge: tab.badge }} />
      ))}
    </Tabs>
  );
}
