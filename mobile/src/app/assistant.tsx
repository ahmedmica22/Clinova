import { Screen } from "../components/Screen";
import { Text } from "../components/Text";
import { useLanguage } from "../i18n/LanguageContext";

export default function Assistant() {
  const { t } = useLanguage();
  return (
    <Screen>
      <Text variant="muted">{t.assistantSoon}</Text>
    </Screen>
  );
}
