import { useRouter } from "expo-router";
import { MaterialCommunityIcons } from "@expo/vector-icons";
import { StyleSheet, View } from "react-native";
import { type Doctor, type Page } from "../../api/types";
import { FadeIn, PressScale } from "../../components/motion";
import { EmptyState } from "../../components/EmptyState";
import { Pill } from "../../components/Pill";
import { Screen } from "../../components/Screen";
import { Skeleton } from "../../components/Skeleton";
import { SectionHeader } from "../../components/SectionHeader";
import { Text } from "../../components/Text";
import { radius, shadows, spacing } from "../../components/theme";
import type { ThemeColors } from "../../components/theme";
import { useTheme, useThemeStyles } from "../../components/ThemeContext";
import { useLoad } from "../../components/useLoad";
import { byTime, isUpcoming } from "../../features/appointments/isUpcoming";
import { useProfile } from "../../features/account/useProfile";
import { UpcomingHero } from "../../features/appointments/UpcomingHero";
import { useAppointments } from "../../features/appointments/useAppointments";
import { DoctorCard } from "../../features/booking/DoctorCard";
import { SpecialtyTiles } from "../../features/booking/SpecialtyTiles";
import { useSpecialties } from "../../features/booking/useSpecialties";
import { useUnreadNotices } from "../../features/notifications/useUnreadNotices";
import { useSession } from "../../features/session/SessionContext";
import { useLanguage } from "../../i18n/LanguageContext";

export default function Home() {
  const { colors } = useTheme();
  const styles = useThemeStyles(makeStyles);
  const { api } = useSession();
  const { t } = useLanguage();
  const router = useRouter();
  const profile = useProfile();
  const appointments = useAppointments();
  const notices = useUnreadNotices();
  const specialties = useSpecialties();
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
        <PressScale accessibilityRole="button" accessibilityLabel={t.notifications}
          style={styles.notification} onPress={() => router.push("/notifications")}>
          <MaterialCommunityIcons name="bell-outline" size={23} color={colors.primaryDark} />
          {unread > 0 && <View style={styles.badge}><Text style={styles.badgeText}>{unread > 99 ? "99+" : unread}</Text></View>}
        </PressScale>
      </FadeIn>

      <PressScale accessibilityRole="search" style={styles.search} onPress={() => router.navigate("/explore")}>
        <View style={styles.searchText}>
          <MaterialCommunityIcons name="magnify" size={22} color={colors.muted} />
          <Text variant="muted" numberOfLines={1} style={{ flex: 1 }}>{t.searchDoctors}</Text>
        </View>
        <Pill label={t.filters} />
      </PressScale>

      <UpcomingHero appointment={next} />

      <SectionHeader title={t.specialties} action={t.seeAll} onPress={() => router.navigate("/explore")} />
      <SpecialtyTiles specialties={specialties.data?.slice(0, 4) ?? []} />

      <SectionHeader title={t.availableDoctors} action={t.seeAll} onPress={() => router.navigate("/explore")} />
      {doctors.loading && !doctors.data && <Skeleton label={t.loading} count={2} />}
      {doctors.data?.items.length === 0 && <EmptyState icon="account-search-outline" message={t.noDoctors} />}
      {doctors.data?.items.map((doctor, index) => (
        <DoctorCard key={doctor.id} doctor={doctor} order={index + 2} />
      ))}
    </Screen>
  );
}

const makeStyles = (colors: ThemeColors) => StyleSheet.create({
  header: { flexDirection: "row", alignItems: "center", gap: spacing.medium },
  greeting: { flex: 1 },
  notification: { width: 46, height: 46, borderRadius: 23, backgroundColor: colors.surface, borderWidth: 1,
    borderColor: colors.border, boxShadow: shadows.card, alignItems: "center", justifyContent: "center" },
  badge: { position: "absolute", top: -3, end: -4, backgroundColor: colors.danger, borderRadius: radius.pill,
    minWidth: 18, paddingHorizontal: 3, alignItems: "center" },
  badgeText: { color: colors.surface, fontSize: 10, fontWeight: "700" },
  searchText: { flex: 1, flexDirection: "row", alignItems: "center", gap: spacing.small },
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
    boxShadow: shadows.card,
  },
});
