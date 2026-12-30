import { StyleSheet, View } from "react-native";
import { SenderType, type ChatMessage } from "../../api/types";
import { FadeIn } from "../../components/motion";
import { Text } from "../../components/Text";
import { colors, radius, spacing } from "../../components/theme";

export function MessageBubble({ message }: { message: ChatMessage }) {
  const own = message.sender === SenderType.Patient;
  return (
    <FadeIn>
      <View style={[styles.bubble, own ? styles.own : styles.reply]}>
        <Text style={own && styles.ownText}>{message.content}</Text>
      </View>
    </FadeIn>
  );
}

const styles = StyleSheet.create({
  bubble: { borderRadius: radius.large, padding: spacing.medium, maxWidth: "85%" },
  own: { alignSelf: "flex-end", backgroundColor: colors.primary, borderBottomEndRadius: 4 },
  ownText: { color: colors.surface },
  reply: {
    alignSelf: "flex-start",
    backgroundColor: colors.surface,
    borderColor: colors.border,
    borderWidth: 1,
    borderBottomStartRadius: 4,
  },
});
