import { beforeEach, describe, expect, it } from "vitest";
import {
  getAccessToken,
  readAuthentication,
  writeAuthentication
} from "./tokenStorage";

const values = new Map<string, string>();

Object.defineProperty(globalThis, "sessionStorage", {
  value: {
    getItem: (key: string) => values.get(key) ?? null,
    setItem: (key: string, value: string) => values.set(key, value),
    removeItem: (key: string) => values.delete(key)
  }
});

describe("authentication storage", () => {
  beforeEach(() => values.clear());

  it("stores a valid token", () => {
    writeAuthentication({
      accessToken: "token",
      expiresAtUtc: new Date(Date.now() + 60_000).toISOString()
    });

    expect(getAccessToken()).toBe("token");
    expect(readAuthentication()).not.toBeNull();
  });

  it("removes an expired token", () => {
    writeAuthentication({
      accessToken: "expired",
      expiresAtUtc: new Date(Date.now() - 60_000).toISOString()
    });

    expect(readAuthentication()).toBeNull();
    expect(getAccessToken()).toBeNull();
  });
});
