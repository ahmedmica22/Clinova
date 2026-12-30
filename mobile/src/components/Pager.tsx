import { useLanguage } from "../i18n/LanguageContext";
import { Button } from "./Button";

export function Pager({ page, hasNext, onChange }: { page: number; hasNext: boolean; onChange: (page: number) => void }) {
  const { t } = useLanguage();
  return (
    <>
      {page > 1 && <Button title={t.previous} variant="outlined" onPress={() => onChange(page - 1)} />}
      {hasNext && <Button title={t.next} variant="outlined" onPress={() => onChange(page + 1)} />}
    </>
  );
}
