export type HealthStatus = "Healthy" | "Degraded" | "Unhealthy";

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

export interface LoginCommand {
  readonly userName: string;
  readonly password: string;
}

export interface LoginResult {
  readonly succeeded: boolean;
  readonly accessToken: string | null;
  readonly expiresAtUtc: string | null;
  readonly user: CurrentUser | null;
  readonly errorCode: string | null;
  readonly errorMessage: string | null;
}

export interface PagedResult<T> {
  readonly items: readonly T[];
  readonly page: number;
  readonly pageSize: number;
  readonly totalCount: number;
  readonly totalPages: number;
}

export interface UserListItem {
  readonly id: string;
  readonly userName: string;
  readonly displayName: string;
  readonly email: string | null;
  readonly isActive: boolean;
  readonly isLocked: boolean;
  readonly lockedUntilUtc: string | null;
  readonly lastLoginAtUtc: string | null;
  readonly createdAtUtc: string;
  readonly roles: readonly string[];
}

export interface UserDetails {
  readonly id: string;
  readonly userName: string;
  readonly displayName: string;
  readonly email: string | null;
  readonly isActive: boolean;
  readonly isDeleted: boolean;
  readonly mustChangePassword: boolean;
  readonly failedLoginCount: number;
  readonly lockedUntilUtc: string | null;
  readonly lastLoginAtUtc: string | null;
  readonly createdAtUtc: string;
  readonly updatedAtUtc: string | null;
  readonly roles: readonly string[];
}

export interface CreateUserCommand {
  readonly userName: string;
  readonly displayName: string;
  readonly password: string;
  readonly email: string | null;
  readonly roleIds: readonly string[] | null;
}

export interface UpdateUserCommand {
  readonly displayName: string;
  readonly email: string | null;
}

export interface ResetUserPasswordCommand {
  readonly password: string;
  readonly mustChangePassword: boolean;
}

export interface RoleListItem {
  readonly id: string;
  readonly name: string;
  readonly displayName: string;
  readonly description: string | null;
  readonly isSystemRole: boolean;
  readonly isActive: boolean;
  readonly createdAtUtc: string;
  readonly updatedAtUtc: string | null;
  readonly permissionCount: number;
}

export interface ApiErrorBody {
  readonly errorCode?: string;
  readonly errorMessage?: string;
}

export interface PermissionListItem {
  readonly id: string;
  readonly name: string;
  readonly displayName: string;
  readonly description: string | null;
}

export interface RoleDetails {
  readonly id: string;
  readonly name: string;
  readonly displayName: string;
  readonly description: string | null;
  readonly isSystemRole: boolean;
  readonly isActive: boolean;
  readonly createdAtUtc: string;
  readonly updatedAtUtc: string | null;
  readonly permissions: readonly PermissionListItem[];
}

export interface CreateRoleCommand {
  readonly name: string;
  readonly displayName: string;
  readonly description: string | null;
  readonly permissionIds: readonly string[] | null;
}

export interface UpdateRoleCommand {
  readonly displayName: string;
  readonly description: string | null;
}

export interface AuditEventListItem {
  readonly id: string;
  readonly eventType: string;
  readonly entityType: string;
  readonly entityId: string | null;
  readonly dataJson: string;
  readonly occurredAtUtc: string;
  readonly actorUserId: string | null;
  readonly actorName: string | null;
  readonly correlationId: string;
  readonly sourceIpAddress: string | null;
}
