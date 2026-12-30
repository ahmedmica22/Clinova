import { createContext, use, useEffect, useMemo, useState, type PropsWithChildren } from "react";
import { ApiClient } from "../../api/ApiClient";
import { useLanguage } from "../../i18n/LanguageContext";
import { registerDevice, removeDevice } from "../push/simulatedDevice";

interface Session {
  api: ApiClient;
  signedIn: boolean | null; // null while the stored session is being read
  signIn(email: string, password: string): Promise<void>;
  signOut(): Promise<void>;
}

const SessionContext = createContext<Session | null>(null);

export function SessionProvider({ children }: PropsWithChildren) {
  const { language } = useLanguage();
  const [signedIn, setSignedIn] = useState<boolean | null>(null);
  const [languageRef] = useState(() => ({ current: language }));
  languageRef.current = language;
  const [api] = useState(
    () =>
      new ApiClient(
        () => languageRef.current,
        () => setSignedIn(false),
      ),
  );

  useEffect(() => {
    api.restore().then(setSignedIn, () => setSignedIn(false));
  }, [api]);

  const session = useMemo<Session>(
    () => ({
      api,
      signedIn,
      async signIn(email, password) {
        await api.signIn(email, password);
        setSignedIn(true);
        // A failed registration only means no push; signing in still works.
        registerDevice(api).catch(() => undefined);
      },
      async signOut() {
        await removeDevice(api).catch(() => undefined);
        await api.signOut();
        setSignedIn(false);
      },
    }),
    [api, signedIn],
  );

  return <SessionContext value={session}>{children}</SessionContext>;
}

export const useSession = () => use(SessionContext)!;
