const storageKey = "noviq.rtg.auth";

export interface StoredAuthentication {
  readonly accessToken: string;
  readonly expiresAtUtc: string;
}

export function readAuthentication(): StoredAuthentication | null {
  const raw = sessionStorage.getItem(storageKey);
  if (!raw) return null;

  try {
    const value = JSON.parse(raw) as StoredAuthentication;
    if (
      !value.accessToken ||
      !value.expiresAtUtc ||
      Date.parse(value.expiresAtUtc) <= Date.now()
    ) {
      clearAuthentication();
      return null;
    }

    return value;
  } catch {
    clearAuthentication();
    return null;
  }
}

export function writeAuthentication(value: StoredAuthentication): void {
  sessionStorage.setItem(storageKey, JSON.stringify(value));
}

export function clearAuthentication(): void {
  sessionStorage.removeItem(storageKey);
}

export function getAccessToken(): string | null {
  return readAuthentication()?.accessToken ?? null;
}
