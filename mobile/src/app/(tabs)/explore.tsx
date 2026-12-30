import { useLocalSearchParams, useRouter } from "expo-router";
import { useEffect, useState } from "react";
import type { Doctor, Option, Page } from "../../api/types";
import { Chips } from "../../components/Chips";
import { Field } from "../../components/Field";
import { Loadable } from "../../components/Loadable";
import { Pager } from "../../components/Pager";
import { Screen } from "../../components/Screen";
import { Text } from "../../components/Text";
import { useLoad } from "../../components/useLoad";
import { DoctorCard } from "../../features/booking/DoctorCard";
import { DoctorFilters, filterQuery, noFilters } from "../../features/booking/DoctorFilters";
import { useSession } from "../../features/session/SessionContext";
import { useLanguage } from "../../i18n/LanguageContext";

export default function Explore() {
  const { api } = useSession();
  const { t } = useLanguage();
  const router = useRouter();
  const chosen = useLocalSearchParams<{ specialtyId?: string }>().specialtyId;
  const [name, setName] = useState("");
  const [specialtyId, setSpecialtyId] = useState(0);
  const [sort, setSort] = useState("fee");
  const [filters, setFilters] = useState(noFilters);
  const [page, setPage] = useState(1);

  // A specialty tile on the home screen opens this tab with its specialty chosen.
  useEffect(() => {
    if (!chosen) return;
    setSpecialtyId(Number(chosen));
    setPage(1);
    router.setParams({ specialtyId: undefined });
  }, [chosen, router]);

  const query = `name=${encodeURIComponent(name)}&sort=${sort}&page=${page}${specialtyId ? `&specialtyId=${specialtyId}` : ""}${filterQuery(filters)}`;
  const specialties = useLoad("specialties", () => api.get<Option[]>("/api/catalog/specialties"));
  const doctors = useLoad(query, () => api.get<Page<Doctor>>(`/api/catalog/doctors?${query}`));
  const filter = <T,>(apply: (value: T) => void) => (value: T) => {
    apply(value);
    setPage(1);
  };

  return (
    <Screen noHeader onRefresh={doctors.reload} refreshing={doctors.loading}>
      <Text variant="heading">{t.findDoctor}</Text>
      <Text variant="muted">{t.searchByNameOrSpecialty}</Text>
      <Field label={t.searchByName} value={name} onChangeText={filter(setName)} />
      <Chips
        selected={specialtyId}
        onSelect={filter(setSpecialtyId)}
        options={[
          { value: 0, label: t.allSpecialties },
          ...(specialties.data ?? []).map((item) => ({ value: item.id, label: item.name })),
        ]}
      />
      <Chips
        selected={sort}
        onSelect={filter(setSort)}
        options={[
          { value: "fee", label: t.sortFee },
          { value: "rating", label: t.sortRating },
          { value: "earliest", label: t.sortEarliest },
        ]}
      />
      <DoctorFilters value={filters} onChange={filter(setFilters)} />
      <Loadable load={doctors}>
        {(result) => (
          <>
            {result.items.length === 0 && <Text variant="muted">{t.empty}</Text>}
            {result.items.map((doctor, index) => (
              <DoctorCard key={doctor.id} doctor={doctor} order={index} />
            ))}
            <Pager page={page} hasNext={page * result.pageSize < result.total} onChange={setPage} />
            <Text variant="muted">{t.verifiedOnly}</Text>
          </>
        )}
      </Loadable>
    </Screen>
  );
}
