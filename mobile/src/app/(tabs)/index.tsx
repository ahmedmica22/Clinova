import { useRouter } from "expo-router";
import { StyleSheet, View } from "react-native";
import { LiveTopic, type AccountProfile, type Doctor, type NotificationPage, type Option, type Page } from "../../api/types";
import { FadeIn, PressScale } from "../../components/motion";
import { Pill } from "../../components/Pill";
import { Screen } from "../../components/Screen";
import { SectionHeader } from "../../components/SectionHeader";
import { Text } from "../../components/Text";
import { colors, radius, spacing } from "../../components/theme";
import { useLoad } from "../../components/useLoad";
import { byTime, isUpcoming } from "../../features/appointments/isUpcoming";
import { UpcomingHero } from "../../features/appointments/UpcomingHero";
import { useAppointments } from "../../features/appointments/useAppointments";
import { DoctorCard } from "../../features/booking/DoctorCard";
import { SpecialtyTiles } from "../../features/booking/SpecialtyTiles";
import { useSession } from "../../features/session/SessionContext";
import { useLanguage } from "../../i18n/LanguageContext";

export default function Home() {
  const { api } = useSession();
  const { t } = useLanguage();
  const router = useRouter();
  const profile = useLoad("profile", () => api.get<AccountProfile>("/api/patient/account/profile"));
  const appointments = useAppointments();
  const notices = useLoad("unread", () => api.get<NotificationPage>("/api/patient/notifications"), [LiveTopic.Notification]);
  const specialties = useLoad("specialties", () => api.get<Option[]>("/api/catalog/specialties"));
  const doctors = useLoad("home-doctors", () =>
    api.get<Page<Doctor>>("/api/catalog/doctors?sort=earliest&availableOnly=true&page=1&pageSize=3"),
  );

  const greeting = new Date().getHours() < 12 ? t.goodMorning : t.goodEvening;
  const firstName = profile.data?.firstName;
  const unread = notices.data?.unread ?? 0;
  const next = appointments.data?.filter(isUpcoming).sort(byTime)[0];
  const reload = () => [profile, appointments, notices, specialties, doctors].forEach((load) => load.reload());

  return (
    <Screen noHeader onRefresh={reload} refreshing={appointments.loading}>
      <FadeIn style={styles.header}>
        <View style={styles.greeting}>
          <Text variant="heading">{firstName ? `${greeting}${t.comma} ${firstName}` : greeting}</Text>
          <Text variant="muted">{t.howHelp}</Text>
        </View>
        <PressScale accessibilityRole="button" onPress={() => router.push("/notifications")}>
          <Pill label={unread ? `${unread} ${t.newAlerts}` : t.notifications} />
        </PressScale>
      </FadeIn>

      <PressScale accessibilityRole="search" style={styles.search} onPress={() => router.navigate("/explore")}>
        <Text variant="muted">{t.searchDoctors}</Text>
        <Pill label={t.filters} />
      </PressScale>

      <UpcomingHero appointment={next} />

      <SectionHeader title={t.specialties} action={t.seeAll} onPress={() => router.navigate("/explore")} />
      <SpecialtyTiles specialties={specialties.data?.slice(0, 4) ?? []} />

      <SectionHeader title={t.availableDoctors} action={t.seeAll} onPress={() => router.navigate("/explore")} />
      {doctors.data?.items.length === 0 && <Text variant="muted">{t.empty}</Text>}
      {doctors.data?.items.map((doctor, index) => (
        <DoctorCard key={doctor.id} doctor={doctor} order={index + 2} />
      ))}
    </Screen>
  );
}

const styles = StyleSheet.create({
  header: { flexDirection: "row", alignItems: "flex-start", gap: spacing.medium },
  greeting: { flex: 1 },
  search: {
    flexDirection: "row",
    justifyContent: "space-between",
    alignItems: "center",
    backgroundColor: colors.surface,
    borderColor: colors.border,
    borderWidth: 1,
    borderRadius: radius.medium,
    padding: spacing.medium,
    minHeight: 54,
  },
});
