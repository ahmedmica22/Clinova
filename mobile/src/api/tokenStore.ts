import * as SecureStore from "expo-secure-store";
import type { PatientSession } from "./types";

const KEY = "clinova.session";

// Tokens are kept in the Android Keystore / iOS Keychain, never in plain storage.
export const tokenStore = {
  async load(): Promise<PatientSession | null> {
    const value = await SecureStore.getItemAsync(KEY);
    return value ? (JSON.parse(value) as PatientSession) : null;
  },
  save: (session: PatientSession) => SecureStore.setItemAsync(KEY, JSON.stringify(session)),
  clear: () => SecureStore.deleteItemAsync(KEY),
};
