import { useState } from "react";
import type { Option } from "../../api/types";
import { Button } from "../../components/Button";
import { Chips } from "../../components/Chips";
import { Field } from "../../components/Field";
import { Text } from "../../components/Text";
import { useLoad } from "../../components/useLoad";
import { useLanguage } from "../../i18n/LanguageContext";
import { useSession } from "../session/SessionContext";

export interface Filters {
  governorate: string;
  area: string;
  clinicId: number;
  maxFee: string;
  minRating: number;
  availableOnly: number;
}

export const noFilters: Filters = { governorate: "", area: "", clinicId: 0, maxFee: "", minRating: 0, availableOnly: 0 };

// Only the chosen filters are sent.
export function filterQuery({ governorate, area, clinicId, maxFee, minRating, availableOnly }: Filters) {
  const chosen = {
    governorate: governorate.trim(),
    area: area.trim(),
    clinicId: clinicId || "",
    maxFee: Number(maxFee) > 0 ? Number(maxFee) : "",
    minRating: minRating || "",
    availableOnly: availableOnly ? "true" : "",
  };
  return Object.entries(chosen)
    .filter(([, value]) => value !== "")
    .map(([name, value]) => `&${name}=${encodeURIComponent(value)}`)
    .join("");
}

export function DoctorFilters({ value, onChange }: { value: Filters; onChange: (value: Filters) => void }) {
  const { api } = useSession();
  const { t } = useLanguage();
  const [open, setOpen] = useState(false);
  const clinics = useLoad("clinics", () => api.get<Option[]>("/api/catalog/clinics"));
  const set = <K extends keyof Filters>(name: K) => (next: Filters[K]) => onChange({ ...value, [name]: next });

  if (!open) return <Button title={t.filters} variant="outlined" onPress={() => setOpen(true)} />;
  return (
    <>
      <Field label={t.governorate} value={value.governorate} onChangeText={set("governorate")} />
      <Field label={t.area} value={value.area} onChangeText={set("area")} />
      <Field label={t.maxFee} value={value.maxFee} onChangeText={set("maxFee")} keyboardType="numeric" />
      <Text variant="muted">{t.clinic}</Text>
      <Chips
        selected={value.clinicId}
        onSelect={set("clinicId")}
        options={[{ value: 0, label: t.any }, ...(clinics.data ?? []).map((c) => ({ value: c.id, label: c.name }))]}
      />
      <Text variant="muted">{t.rating}</Text>
      <Chips
        selected={value.minRating}
        onSelect={set("minRating")}
        options={[{ value: 0, label: t.any }, ...[3, 4, 5].map((stars) => ({ value: stars, label: `${stars}+ ★` }))]}
      />
      <Chips
        selected={value.availableOnly}
        onSelect={set("availableOnly")}
        options={[
          { value: 0, label: t.any },
          { value: 1, label: t.availableOnly },
        ]}
      />
      <Button title={t.clearFilters} variant="outlined" onPress={() => onChange(noFilters)} />
      <Button title={t.showDoctors} onPress={() => setOpen(false)} />
    </>
  );
}
