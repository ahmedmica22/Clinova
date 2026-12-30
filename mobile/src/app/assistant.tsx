import { useRouter } from "expo-router";
import { useState } from "react";
import { ActionMessage } from "../components/ActionMessage";
import { Button } from "../components/Button";
import { Field } from "../components/Field";
import { Screen } from "../components/Screen";
import { Text } from "../components/Text";
import { History } from "../features/assistant/History";
import { MessageBubble } from "../features/assistant/MessageBubble";
import { useChat } from "../features/assistant/useChat";
import { DoctorCard } from "../features/booking/DoctorCard";
import { useLanguage } from "../i18n/LanguageContext";

// Booking is never done from the chat: the patient picks a time on the booking screen.
export default function Assistant() {
  const { t } = useLanguage();
  const router = useRouter();
  const chat = useChat();
  const [question, setQuestion] = useState("");
  const [showHistory, setShowHistory] = useState(false);

  async function send() {
    if (await chat.ask(question.trim())) setQuestion("");
  }

  if (showHistory)
    return (
      <Screen>
        <Button title={t.assistant} variant="outlined" onPress={() => setShowHistory(false)} />
        <History
          onOpen={async (id) => {
            if (await chat.open(id)) setShowHistory(false);
          }}
          onDeleted={(id) => id === chat.conversationId && chat.reset()}
        />
      </Screen>
    );

  return (
    <Screen>
      <Text variant="muted">{t.assistantNote}</Text>
      <Button title={t.history} variant="outlined" onPress={() => setShowHistory(true)} />
      {chat.messages.length > 0 && <Button title={t.newConversation} variant="outlined" onPress={chat.reset} />}
      {chat.messages.map((message) => (
        <MessageBubble key={message.id} message={message} />
      ))}
      {chat.doctors.map((doctor) => (
        <DoctorCard
          key={doctor.id}
          doctor={doctor}
          onBook={() => router.push({ pathname: "/book/[doctorId]", params: { doctorId: doctor.id, name: doctor.name } })}
        />
      ))}
      <ActionMessage message={chat.message} />
      <Field label={t.question} value={question} onChangeText={setQuestion} maxLength={500} multiline autoCapitalize="sentences" />
      <Button title={t.send} disabled={chat.busy || !question.trim()} onPress={send} />
    </Screen>
  );
}
