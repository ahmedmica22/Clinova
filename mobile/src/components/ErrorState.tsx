import { StyleSheet } from "react-native";
import { useLanguage } from "../i18n/LanguageContext";
import { Button } from "./Button";
import { IconBadge } from "./IconBadge";
import { FadeIn } from "./motion";
import { Text } from "./Text";
import { spacing } from "./theme";

// A failed load, said plainly, with a way to try again.
export function ErrorState({ message, onRetry }: { message: string; onRetry: () => void }) {
  const { t } = useLanguage();
  return (
    <FadeIn style={styles.box}>
      <IconBadge icon="cloud-alert-outline" tone="danger" size={72} />
      <Text variant="error" style={styles.message}>{message}</Text>
      <Button title={t.retry} icon="refresh" variant="outlined" onPress={onRetry} />
    </FadeIn>
  );
}

const styles = StyleSheet.create({
  box: { alignItems: "center", gap: spacing.large, paddingVertical: spacing.xlarge },
  message: { textAlign: "center" },
});
