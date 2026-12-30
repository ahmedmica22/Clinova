import * as SecureStore from "../../api/deviceStorage";
import { Platform } from "react-native";
import type { ApiClient } from "../../api/ApiClient";
import { DevicePlatform } from "../../api/types";

const KEY = "clinova.device";

// Stands in for the FCM device token until a Firebase project exists. The server's push is simulated too.
async function deviceToken() {
  let token = await SecureStore.getItemAsync(KEY);
  if (!token) {
    token = `sim-${Date.now().toString(36)}-${Math.random().toString(36).slice(2)}`;
    await SecureStore.setItemAsync(KEY, token);
  }
  return token;
}

export async function registerDevice(api: ApiClient) {
  if (Platform.OS === "web") return;
  const platform = Platform.OS === "ios" ? DevicePlatform.IOS : DevicePlatform.Android;
  await api.post("/api/patient/devices", { token: await deviceToken(), platform });
}

export async function removeDevice(api: ApiClient) {
  if (Platform.OS === "web") return;
  await api.post("/api/patient/devices/remove", { token: await deviceToken() });
}
