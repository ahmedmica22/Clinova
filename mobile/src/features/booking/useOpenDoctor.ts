import { useRouter } from "expo-router";
import type { Doctor } from "../../api/types";

// The booking screen shows the profile that the list already loaded.
export function useOpenDoctor() {
  const router = useRouter();
  return (doctor: Doctor) =>
    router.push({
      pathname: "/book/[doctorId]",
      params: { doctorId: doctor.id, name: doctor.name, profile: JSON.stringify(doctor) },
    });
}
