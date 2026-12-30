import type { Page, PublicReview } from "../../api/types";
import { Card } from "../../components/Card";
import { Text } from "../../components/Text";
import { useLoad } from "../../components/useLoad";
import { day } from "../../format";
import { useLanguage } from "../../i18n/LanguageContext";
import { useSession } from "../session/SessionContext";

export function DoctorReviews({ doctorId }: { doctorId: string }) {
  const { api } = useSession();
  const { t } = useLanguage();
  const reviews = useLoad(`reviews-${doctorId}`, () => api.get<Page<PublicReview>>(`/api/catalog/doctors/${doctorId}/reviews`));
  if (!reviews.data?.items.length) return null;
  return (
    <>
      <Text variant="title">{t.reviews}</Text>
      {reviews.data.items.map((review, index) => (
        <Card key={index} order={index}>
          <Text variant="accent">{"★".repeat(review.rating)}</Text>
          {review.comment ? <Text>{review.comment}</Text> : null}
          <Text variant="muted">{day(review.createdAt)}</Text>
        </Card>
      ))}
    </>
  );
}
