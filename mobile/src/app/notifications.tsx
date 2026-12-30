import { useRouter } from "expo-router";
import { useState } from "react";
import { LiveTopic, type Notification, type NotificationPage } from "../api/types";
import { ActionMessage } from "../components/ActionMessage";
import { Button } from "../components/Button";
import { Card } from "../components/Card";
import { Loadable } from "../components/Loadable";
import { Pager } from "../components/Pager";
import { Screen } from "../components/Screen";
import { Text } from "../components/Text";
import { useAction } from "../components/useAction";
import { useLoad } from "../components/useLoad";
import { useSession } from "../features/session/SessionContext";
import { day } from "../format";
import { useLanguage } from "../i18n/LanguageContext";

export default function Notifications() {
  const { api } = useSession();
  const { t } = useLanguage();
  const router = useRouter();
  const action = useAction();
  const [page, setPage] = useState(1);
  const notices = useLoad(
    `notifications-${page}`,
    () => api.get<NotificationPage>(`/api/patient/notifications?page=${page}`),
    [LiveTopic.Notification],
  );

  async function open(notice: Notification) {
    if (!notice.isRead) await action.run(() => api.post(`/api/patient/notifications/${notice.id}/read`));
    if (notice.appointmentId) router.push({ pathname: "/appointment/[id]", params: { id: notice.appointmentId } });
    else notices.reload();
  }

  async function readAll() {
    if (await action.run(() => api.post("/api/patient/notifications/read-all"))) notices.reload();
  }

  return (
    <Screen onRefresh={notices.reload} refreshing={notices.loading}>
      <ActionMessage message={action.message} />
      <Loadable load={notices}>
        {(result) => (
          <>
            {result.items.length === 0 && <Text variant="muted">{t.empty}</Text>}
            {result.unread > 0 && <Button title={t.markAllRead} variant="outlined" onPress={readAll} />}
            {result.items.map((notice, index) => (
              <Card key={notice.id} order={index} tone={notice.isRead ? "plain" : "tint"} onPress={() => open(notice)}>
                <Text variant={notice.isRead ? "body" : "title"}>{t.notices[notice.type]}</Text>
                <Text variant="muted">{day(notice.createdAt)}</Text>
              </Card>
            ))}
            <Pager page={page} hasNext={page * result.pageSize < result.total} onChange={setPage} />
          </>
        )}
      </Loadable>
    </Screen>
  );
}
