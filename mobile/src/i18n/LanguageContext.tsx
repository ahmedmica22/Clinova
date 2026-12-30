import { getLocales } from "expo-localization";
import * as SecureStore from "../api/deviceStorage";
import { createContext, use, useEffect, useMemo, useState, type PropsWithChildren } from "react";
import { ar } from "./ar";
import { en } from "./en";

export type Language = "en" | "ar";

interface Translation {
  language: Language;
  direction: "ltr" | "rtl";
  t: typeof en;
  setLanguage(language: Language): void;
}

const KEY = "clinova.language";
const LanguageContext = createContext<Translation | null>(null);

export function LanguageProvider({ children }: PropsWithChildren) {
  const [language, setState] = useState<Language>(getLocales()[0]?.languageCode === "ar" ? "ar" : "en");

  useEffect(() => {
    SecureStore.getItemAsync(KEY).then((saved) => {
      if (saved === "en" || saved === "ar") setState(saved);
    });
  }, []);

  const value = useMemo<Translation>(
    () => ({
      language,
      direction: language === "ar" ? "rtl" : "ltr",
      t: language === "ar" ? ar : en,
      setLanguage(next) {
        setState(next);
        SecureStore.setItemAsync(KEY, next);
      },
    }),
    [language],
  );

  return <LanguageContext value={value}>{children}</LanguageContext>;
}

export const useLanguage = () => use(LanguageContext)!;
