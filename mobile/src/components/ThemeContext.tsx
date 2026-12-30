import { createContext, use, useEffect, useMemo, useState, type PropsWithChildren } from "react";
import { getItemAsync, setItemAsync } from "../api/deviceStorage";
import { colors, darkColors, type ThemeColors } from "./theme";

interface ThemeSettings {
  colors: ThemeColors;
  dark: boolean;
  setDark: (value: boolean) => void;
}

const ThemeContext = createContext<ThemeSettings | null>(null);
const key = "clinova.darkMode";

export function ThemeProvider({ children }: PropsWithChildren) {
  const [dark, setDarkState] = useState(false);
  useEffect(() => {
    getItemAsync(key).then(value => setDarkState(value === "true")).catch(() => undefined);
  }, []);
  const value = useMemo<ThemeSettings>(() => ({
    colors: dark ? darkColors : colors,
    dark,
    setDark(next) {
      setDarkState(next);
      setItemAsync(key, String(next)).catch(() => undefined);
    },
  }), [dark]);
  return <ThemeContext value={value}>{children}</ThemeContext>;
}

export function useTheme() {
  const value = use(ThemeContext);
  if (!value) throw new Error("ThemeProvider is required.");
  return value;
}

// A component's styles in the current colours, rebuilt only when the theme changes.
export function useThemeStyles<T>(factory: (palette: ThemeColors) => T): T {
  const { colors } = useTheme();
  return useMemo(() => factory(colors), [factory, colors]);
}
