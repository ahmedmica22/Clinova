import { isStrongPassword } from "./passwordRules";

export interface Registration {
  email: string;
  password: string;
  firstName: string;
  lastName: string;
  dateOfBirth: string; // YYYY-MM-DD
}

// A real calendar day before today.
function isPastDate(value: string) {
  const date = new Date(`${value}T00:00:00Z`);
  return (
    /^\d{4}-\d{2}-\d{2}$/.test(value) &&
    !Number.isNaN(date.getTime()) &&
    date.toISOString().slice(0, 10) === value &&
    date.getTime() < Date.now()
  );
}

// The translation key of the first thing to correct, or null when the form can be sent.
export function registrationProblem(form: Registration) {
  if (Object.values(form).some((value) => !value.trim())) return "requiredFields";
  if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(form.email.trim())) return "invalidEmail";
  if (!isStrongPassword(form.password)) return "passwordHint";
  if (!isPastDate(form.dateOfBirth)) return "invalidBirthDate";
  return null;
}
