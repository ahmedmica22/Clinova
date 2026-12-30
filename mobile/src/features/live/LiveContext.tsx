import { HubConnectionBuilder } from "@microsoft/signalr";
import { createContext, use, useEffect, useState, type PropsWithChildren } from "react";
import { AppState } from "react-native";
import { API_URL } from "../../api/config";
import { useSession } from "../session/SessionContext";

type Listener = (topic: number | null) => void; // null: anything may have changed

const LiveContext = createContext<Set<Listener> | null>(null);

// The hub only says that something changed; screens then fetch the current data again.
export function LiveProvider({ children }: PropsWithChildren) {
  const { api, signedIn } = useSession();
  const [listeners] = useState(() => new Set<Listener>());

  useEffect(() => {
    if (!signedIn) return;
    const publish: Listener = (topic) => listeners.forEach((listener) => listener(topic));
    const connection = new HubConnectionBuilder()
      .withUrl(`${API_URL}/hubs/patient`, { accessTokenFactory: () => api.accessToken })
      .withAutomaticReconnect()
      .build();
    connection.on("changed", (update: { topic: number }) => publish(update.topic));
    // Messages sent while disconnected are lost, so everything is read again.
    connection.onreconnected(() => publish(null));
    const start = () => connection.start().then(() => publish(null), () => undefined);
    start();
    const appState = AppState.addEventListener("change", (state) => {
      if (state !== "active") return;
      if (connection.state === "Disconnected") start();
      else publish(null);
    });
    return () => {
      appState.remove();
      connection.stop();
    };
  }, [api, signedIn, listeners]);

  return <LiveContext value={listeners}>{children}</LiveContext>;
}

export function useLive(topics: readonly number[], onChange: () => void) {
  const listeners = use(LiveContext)!;
  useEffect(() => {
    const listener: Listener = (topic) => {
      if (topic === null || topics.includes(topic)) onChange();
    };
    listeners.add(listener);
    return () => void listeners.delete(listener);
  });
}
