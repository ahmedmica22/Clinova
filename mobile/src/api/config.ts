// 10.0.2.2 is how the Android emulator reaches the computer running the server.
// Use a .env.local file with EXPO_PUBLIC_API_URL for a phone or another host.
export const API_URL = process.env.EXPO_PUBLIC_API_URL ?? "http://10.0.2.2:5146";

export const doctorPhoto = (doctorId: number) => `${API_URL}/api/catalog/doctors/${doctorId}/photo`;
