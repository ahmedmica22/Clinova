import { ApiError } from "./ApiError";
import { API_URL } from "./config";
import { tokenStore } from "./tokenStore";
import type { PatientSession } from "./types";

// Sends authorized requests and renews the access token once when it has expired.
export class ApiClient {
  private session: PatientSession | null = null;
  private renewal: Promise<boolean> | null = null;

  constructor(
    private readonly language: () => string,
    private readonly onSessionLost: () => void,
  ) {}

  async restore() {
    this.session = await tokenStore.load();
    return this.session !== null;
  }

  async signIn(email: string, password: string) {
    const session = await this.post<PatientSession>("/api/patient/account/login", { email, password });
    await this.use(session);
  }

  async signOut() {
    // The local session ends even when the server cannot be reached.
    await this.post("/api/patient/account/logout").catch(() => undefined);
    await this.forget();
  }

  get<T>(path: string) {
    return this.send<T>("GET", path);
  }

  post<T = void>(path: string, body?: unknown) {
    return this.send<T>("POST", path, body);
  }

  upload(path: string, form: FormData) {
    return this.send<void>("POST", path, form);
  }

  // A protected picture as a data URI, so the token never goes into an address. Null when there is none.
  async image(path: string): Promise<string | null> {
    const response = await this.request("GET", path);
    if (response.status === 404) return null;
    if (!response.ok) throw await ApiError.from(response);
    let bytes = "";
    for (const byte of new Uint8Array(await response.arrayBuffer())) bytes += String.fromCharCode(byte);
    return `data:${response.headers.get("content-type")};base64,${btoa(bytes)}`;
  }

  // Renews an expired access token once and repeats the request.
  private async request(method: string, path: string, body?: unknown) {
    let response = await this.fetch(method, path, body);
    if (response.status === 401 && this.session && (await this.renew()))
      response = await this.fetch(method, path, body);
    return response;
  }

  private async send<T>(method: string, path: string, body?: unknown): Promise<T> {
    const response = await this.request(method, path, body);
    if (!response.ok) throw await ApiError.from(response);
    const text = await response.text();
    return (text ? JSON.parse(text) : undefined) as T;
  }

  private async fetch(method: string, path: string, body?: unknown) {
    const headers: Record<string, string> = { "Accept-Language": this.language() };
    // A form sets its own content type, with the boundary between its parts.
    const form = body instanceof FormData;
    if (body !== undefined && !form) headers["Content-Type"] = "application/json";
    if (this.session) headers.Authorization = `Bearer ${this.session.accessToken}`;
    const controller = new AbortController();
    const timeout = setTimeout(() => controller.abort(), 15000);
    try {
      return await fetch(API_URL + path, {
        method,
        headers,
        signal: controller.signal,
        body: body === undefined ? undefined : form ? body : JSON.stringify(body),
      });
    } catch {
      throw new ApiError(0, "");
    } finally {
      clearTimeout(timeout);
    }
  }

  // Requests that fail together share one renewal, because a refresh token works only once.
  private renew() {
    this.renewal ??= this.requestRenewal().finally(() => (this.renewal = null));
    return this.renewal;
  }

  private async requestRenewal() {
    const response = await this.fetch("POST", "/api/patient/account/refresh", {
      refreshToken: this.session?.refreshToken,
    });
    if (response.ok) {
      await this.use((await response.json()) as PatientSession);
      return true;
    }
    if (response.status === 401) {
      await this.forget();
      this.onSessionLost();
    }
    return false;
  }

  private async use(session: PatientSession) {
    this.session = session;
    await tokenStore.save(session);
  }

  private async forget() {
    this.session = null;
    await tokenStore.clear();
  }
}
