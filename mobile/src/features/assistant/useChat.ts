import { useState } from "react";
import type { AssistantReply, ChatMessage, Doctor } from "../../api/types";
import { useAction } from "../../components/useAction";
import { useSession } from "../session/SessionContext";

// The open conversation. A new one is created by the server with its first question.
export function useChat() {
  const { api } = useSession();
  const action = useAction();
  const [conversationId, setConversationId] = useState<number | null>(null);
  const [messages, setMessages] = useState<ChatMessage[]>([]);
  const [doctors, setDoctors] = useState<Doctor[]>([]);

  function reset() {
    setConversationId(null);
    setMessages([]);
    setDoctors([]);
  }

  const open = (id: number) =>
    action.run(async () => {
      const history = await api.get<ChatMessage[]>(`/api/patient/assistant/conversations/${id}`);
      setConversationId(id);
      setMessages(history);
      setDoctors([]);
    });

  const ask = (text: string) =>
    action.run(async () => {
      const reply = await api.post<AssistantReply>("/api/patient/assistant/messages", { conversationId, text });
      setConversationId(reply.conversationId);
      setMessages((previous) => [...previous, reply.question, reply.answer]);
      setDoctors(reply.doctors);
    });

  return { conversationId, messages, doctors, busy: action.busy, message: action.message, open, ask, reset };
}
