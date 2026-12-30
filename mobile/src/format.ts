import type { Language } from "./i18n/LanguageContext";

// The server sends dates as yyyy-MM-dd and times as HH:mm:ss.
// Twelve hours with the period, such as 5:00 PM, in the digits of the language.
export const time = (value: string, language: Language) =>
  new Date(`1970-01-01T${value.slice(0, 5)}:00`).toLocaleTimeString(language === "ar" ? "ar-EG" : "en-US", {
    hour: "numeric",
    minute: "2-digit",
    hour12: true,
  });

export const day = (value: string) => value.slice(0, 10);

const pad = (value: number) => String(value).padStart(2, "0");

export function nextDays(count: number) {
  return Array.from({ length: count }, (_, offset) => {
    const date = new Date();
    date.setDate(date.getDate() + offset);
    return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`;
  });
}

// Noon keeps the calendar day the same in every time zone.
export const localDate = (value: string, language: Language, options: Intl.DateTimeFormatOptions) =>
  new Date(`${day(value)}T12:00:00`).toLocaleDateString(language === "ar" ? "ar-EG" : "en-GB", options);

export function friendlyDay(value: string, language: Language, words: { today: string; tomorrow: string }) {
  const [today, tomorrow] = nextDays(2);
  if (day(value) === today) return words.today;
  if (day(value) === tomorrow) return words.tomorrow;
  return localDate(value, language, { weekday: "short", day: "numeric", month: "short" });
}
