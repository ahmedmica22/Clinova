import { doctorPhoto } from "../../api/config";
import type { Doctor } from "../../api/types";
import { Avatar } from "../../components/Avatar";

// The doctor's picture, or their initials when none was uploaded.
export function DoctorPhoto({ doctor, size }: { doctor: Doctor; size: number }) {
  return <Avatar name={doctor.name} size={size} round photo={doctor.hasPhoto ? doctorPhoto(doctor.id) : undefined} />;
}
