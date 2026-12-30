import { Text } from "./Text";

export function ActionMessage({ message }: { message: { text: string; failed: boolean } | null }) {
  if (!message) return null;
  return (
    <Text variant={message.failed ? "error" : "success"} accessibilityLiveRegion="polite">
      {message.text}
    </Text>
  );
}
