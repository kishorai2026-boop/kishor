export type HealthStatus =
  | "Healthy"
  | "Degraded"
  | "Unhealthy";

export interface HealthCheckEntry {
  readonly name: string;
  readonly status: HealthStatus;
  readonly description?: string | null;
  readonly durationMilliseconds: number;
  readonly data: Readonly<Record<string, unknown>>;
}

export interface HealthResponse {
  readonly status: HealthStatus;
  readonly totalDurationMilliseconds: number;
  readonly checks: readonly HealthCheckEntry[];
}

export interface SystemInfo {
  readonly application: string;
  readonly version: string;
  readonly environment: string;
  readonly framework: string;
  readonly operatingSystem: string;
  readonly processArchitecture: string;
  readonly startedAtUtc: string;
}

export interface CurrentUser {
  readonly id: string;
  readonly userName: string;
  readonly displayName: string;
  readonly email?: string | null;
  readonly roles: readonly string[];
  readonly permissions: readonly string[];
}
