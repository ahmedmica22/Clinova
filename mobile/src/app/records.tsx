import { useState } from "react";
import type { MedicalRecord } from "../api/types";
import { Loadable } from "../components/Loadable";
import { Pager } from "../components/Pager";
import { Screen } from "../components/Screen";
import { useLoad } from "../components/useLoad";
import { RecordCard } from "../features/records/RecordCard";
import { useSession } from "../features/session/SessionContext";
import { useLanguage } from "../i18n/LanguageContext";

// The server returns this many records per page.
const PAGE_SIZE = 50;

export default function Records() {
  const { api } = useSession();
  const { t } = useLanguage();
  const [page, setPage] = useState(1);
  const records = useLoad(`records-${page}`, () => api.get<MedicalRecord[]>(`/api/patient/records?page=${page}`));
  return (
    <Screen onRefresh={records.reload} refreshing={records.loading}>
      <Loadable load={records} empty={{ icon: "folder-heart-outline", message: t.noRecords }}>
        {(list) => (
          <>
            {list.map((record, index) => (
              <RecordCard key={record.id} record={record} order={index} />
            ))}
          </>
        )}
      </Loadable>
      <Pager page={page} hasNext={records.data?.length === PAGE_SIZE} onChange={setPage} />
    </Screen>
  );
}
