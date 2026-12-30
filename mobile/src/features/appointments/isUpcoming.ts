import { AppointmentStatus, type Appointment } from "../../api/types";
import { day, nextDays } from "../../format";

const active: number[] = [AppointmentStatus.Confirmed, AppointmentStatus.CheckedIn, AppointmentStatus.InConsultation];

// Still to happen: not finished, not cancelled and not on an earlier day.
export const isUpcoming = (appointment: Appointment) =>
  active.includes(appointment.status) && day(appointment.date) >= nextDays(1)[0];

export const byTime = (first: Appointment, second: Appointment) =>
  `${first.date}${first.start}`.localeCompare(`${second.date}${second.start}`);
