import { StyleSheet, View } from "react-native";
import { SenderType, type ChatMessage } from "../../api/types";
import { Text } from "../../components/Text";
import { colors, spacing } from "../../components/theme";

export function MessageBubble({ message }: { message: ChatMessage }) {
  const own = message.sender === SenderType.Patient;
  return (
    <View style={[styles.bubble, own ? styles.own : styles.reply]}>
      <Text>{message.content}</Text>
    </View>
  );
}

const styles = StyleSheet.create({
  bubble: { borderRadius: 12, padding: spacing.medium, maxWidth: "85%" },
  own: { alignSelf: "flex-end", backgroundColor: "#e5e2fb" },
  reply: { alignSelf: "flex-start", backgroundColor: colors.surface, borderColor: colors.border, borderWidth: 1 },
});
