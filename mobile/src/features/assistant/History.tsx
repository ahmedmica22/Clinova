import type { Conversation } from "../../api/types";
import { ActionMessage } from "../../components/ActionMessage";
import { Button } from "../../components/Button";
import { Card } from "../../components/Card";
import { Loadable } from "../../components/Loadable";
import { Text } from "../../components/Text";
import { useAction } from "../../components/useAction";
import { useLoad } from "../../components/useLoad";
import { day } from "../../format";
import { useLanguage } from "../../i18n/LanguageContext";
import { useSession } from "../session/SessionContext";

export function History({ onOpen, onDeleted }: { onOpen: (id: number) => void; onDeleted: (id: number) => void }) {
  const { api } = useSession();
  const { t } = useLanguage();
  const action = useAction();
  const conversations = useLoad("conversations", () => api.get<Conversation[]>("/api/patient/assistant/conversations"));

  async function remove(id: number) {
    if (!(await action.run(() => api.delete(`/api/patient/assistant/conversations/${id}`)))) return;
    onDeleted(id);
    conversations.reload();
  }

  return (
    <>
      <ActionMessage message={action.message} />
      <Loadable load={conversations}>
        {(list) => (
          <>
            {list.map((conversation) => (
              <Card key={conversation.id}>
                <Text variant="title">{conversation.title}</Text>
                <Text variant="muted">{day(conversation.updatedAt)}</Text>
                <Button title={t.open} variant="outlined" onPress={() => onOpen(conversation.id)} />
                <Button title={t.delete} variant="danger" disabled={action.busy} onPress={() => remove(conversation.id)} />
              </Card>
            ))}
          </>
        )}
      </Loadable>
    </>
  );
}
