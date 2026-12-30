import { LiveTopic, type QueuePlace as Place } from "../../api/types";
import { Card } from "../../components/Card";
import { Text } from "../../components/Text";
import { useLoad } from "../../components/useLoad";
import { useLanguage } from "../../i18n/LanguageContext";
import { useSession } from "../session/SessionContext";

export function QueuePlace({ appointmentId }: { appointmentId: number }) {
  const { api } = useSession();
  const { t } = useLanguage();
  const place = useLoad(`queue-${appointmentId}`, () => api.get<Place>(`/api/patient/bookings/${appointmentId}/queue`), [
    LiveTopic.Appointment,
  ]);
  if (!place.data) return null;
  return (
    <Card>
      <Text variant="title">{`${t.peopleAhead}: ${place.data.ahead}`}</Text>
    </Card>
  );
}
