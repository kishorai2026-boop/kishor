import type { CurrentUser, LoginResult } from "@noviq/rtg-contracts";
import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useState,
  type PropsWithChildren
} from "react";
import { apiClient } from "../api/client";
import {
  clearAuthentication,
  readAuthentication,
  writeAuthentication
} from "./tokenStorage";

interface LoginOutcome {
  readonly succeeded: boolean;
  readonly errorCode?: string;
  readonly errorMessage?: string;
}

interface AuthContextValue {
  readonly user: CurrentUser | null;
  readonly loading: boolean;
  readonly authenticated: boolean;
  readonly login: (userName: string, password: string) => Promise<LoginOutcome>;
  readonly logout: () => void;
  readonly refresh: () => Promise<void>;
  readonly hasPermission: (permission: string) => boolean;
  readonly hasRole: (role: string) => boolean;
}

const AuthContext = createContext<AuthContextValue | null>(null);

export function AuthProvider({
  children
}: PropsWithChildren): React.JSX.Element {
  const [user, setUser] = useState<CurrentUser | null>(null);
  const [loading, setLoading] = useState(true);

  const logout = useCallback((): void => {
    clearAuthentication();
    setUser(null);
  }, []);

  const refresh = useCallback(async (): Promise<void> => {
    if (!readAuthentication()) {
      setUser(null);
      setLoading(false);
      return;
    }

    try {
      setUser(await apiClient.getCurrentUser());
    } catch {
      logout();
    } finally {
      setLoading(false);
    }
  }, [logout]);

  const login = useCallback(
    async (userName: string, password: string): Promise<LoginOutcome> => {
      let result: LoginResult;

      try {
        result = await apiClient.login({ userName, password });
      } catch {
        return {
          succeeded: false,
          errorCode: "request_failed",
          errorMessage: "Unable to contact the authentication service."
        };
      }

      if (
        !result.succeeded ||
        !result.accessToken ||
        !result.expiresAtUtc ||
        !result.user
      ) {
        return {
          succeeded: false,
          errorCode: result.errorCode ?? "login_failed",
          errorMessage: result.errorMessage ?? "Authentication failed."
        };
      }

      writeAuthentication({
        accessToken: result.accessToken,
        expiresAtUtc: result.expiresAtUtc
      });
      setUser(result.user);
      return { succeeded: true };
    },
    []
  );

  useEffect(() => {
    void refresh();
  }, [refresh]);

  const value = useMemo<AuthContextValue>(
    () => ({
      user,
      loading,
      authenticated: user !== null,
      login,
      logout,
      refresh,
      hasPermission: (permission) =>
        user?.permissions.includes(permission) ?? false,
      hasRole: (role) => user?.roles.includes(role) ?? false
    }),
    [user, loading, login, logout, refresh]
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth(): AuthContextValue {
  const value = useContext(AuthContext);
  if (!value) throw new Error("useAuth must be used inside AuthProvider.");
  return value;
}
