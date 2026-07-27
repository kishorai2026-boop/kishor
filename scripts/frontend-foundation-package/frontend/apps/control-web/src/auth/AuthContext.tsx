import type { CurrentUser } from "@noviq/rtg-contracts";
import {
  createContext,
  useContext,
  useEffect,
  useMemo,
  useState,
  type PropsWithChildren
} from "react";
import { apiClient } from "../api/client";

interface AuthContextValue {
  readonly user: CurrentUser | null;
  readonly loading: boolean;
  readonly refresh: () => Promise<void>;
}

const AuthContext =
  createContext<AuthContextValue | null>(null);

export function AuthProvider({
  children
}: PropsWithChildren): React.JSX.Element {
  const [user, setUser] =
    useState<CurrentUser | null>(null);
  const [loading, setLoading] =
    useState(true);

  async function refresh(): Promise<void> {
    try {
      setUser(
        await apiClient.getCurrentUser()
      );
    } catch {
      setUser(null);
    } finally {
      setLoading(false);
    }
  }

  useEffect(() => {
    void refresh();
  }, []);

  const value = useMemo<AuthContextValue>(
    () => ({
      user,
      loading,
      refresh
    }),
    [user, loading]
  );

  return (
    <AuthContext.Provider value={value}>
      {children}
    </AuthContext.Provider>
  );
}

export function useAuth(): AuthContextValue {
  const value = useContext(AuthContext);

  if (!value) {
    throw new Error(
      "useAuth must be used inside AuthProvider."
    );
  }

  return value;
}
