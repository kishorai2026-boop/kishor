import type {
  ApiErrorBody,
  AuditEventListItem,
  CreateUserCommand,
  CurrentUser,
  HealthResponse,
  LoginCommand,
  LoginResult,
  PagedResult,
  PermissionListItem,
  ResetUserPasswordCommand,
  CreateRoleCommand,
  RoleDetails,
  RoleListItem,
  SystemInfo,
  UpdateRoleCommand,
  UpdateUserCommand,
  UserDetails,
  UserListItem
} from "@noviq/rtg-contracts";

export interface ApiClientOptions {
  readonly baseUrl: string;
  readonly getAccessToken?: () => string | null;
  readonly onUnauthorized?: () => void;
}

export interface UserQuery {
  readonly page?: number;
  readonly pageSize?: number;
  readonly search?: string;
  readonly includeInactive?: boolean;
}

export interface RoleQuery {
  readonly page?: number;
  readonly pageSize?: number;
  readonly search?: string;
  readonly includeInactive?: boolean;
}

export interface AuditQuery {
  readonly page?: number | undefined;
  readonly pageSize?: number | undefined;
  readonly eventType?: string | undefined;
  readonly entityType?: string | undefined;
  readonly entityId?: string | undefined;
  readonly actorUserId?: string | undefined;
  readonly correlationId?: string | undefined;
  readonly occurredFromUtc?: string | undefined;
  readonly occurredToUtc?: string | undefined;
}

export class ApiError extends Error {
  public constructor(
    message: string,
    public readonly status: number,
    public readonly body: unknown
  ) {
    super(message);
    this.name = "ApiError";
  }

  public get errorCode(): string | null {
    const body = this.body as ApiErrorBody | null;
    return body?.errorCode ?? null;
  }

  public get errorMessage(): string | null {
    const body = this.body as ApiErrorBody | null;
    return body?.errorMessage ?? null;
  }
}

export class NoviqApiClient {
  private readonly baseUrl: string;

  public constructor(
    private readonly options: ApiClientOptions
  ) {
    this.baseUrl = options.baseUrl.replace(/\/+$/, "");
  }

  public getLiveHealth(
    signal?: AbortSignal
  ): Promise<HealthResponse> {
    return this.request<HealthResponse>(
      "/health/live",
      { signal: signal ?? null }
    );
  }

  public getReadyHealth(
    signal?: AbortSignal
  ): Promise<HealthResponse> {
    return this.request<HealthResponse>(
      "/health/ready",
      { signal: signal ?? null }
    );
  }

  public getSystemInfo(
    signal?: AbortSignal
  ): Promise<SystemInfo> {
    return this.request<SystemInfo>(
      "/api/system/info",
      { signal: signal ?? null }
    );
  }

  public getCurrentUser(
    signal?: AbortSignal
  ): Promise<CurrentUser> {
    return this.request<CurrentUser>(
      "/api/auth/me",
      { signal: signal ?? null }
    );
  }

  public login(
    command: LoginCommand,
    signal?: AbortSignal
  ): Promise<LoginResult> {
    return this.request<LoginResult>(
      "/api/auth/login",
      {
        method: "POST",
        body: JSON.stringify(command),
        signal: signal ?? null
      },
      false
    );
  }

  public getUsers(
    query: UserQuery = {},
    signal?: AbortSignal
  ): Promise<PagedResult<UserListItem>> {
    const parameters = new URLSearchParams({
      page: String(query.page ?? 1),
      pageSize: String(query.pageSize ?? 25),
      includeInactive: String(query.includeInactive ?? false)
    });

    if (query.search?.trim()) {
      parameters.set("search", query.search.trim());
    }

    return this.request<PagedResult<UserListItem>>(
      `/api/users?${parameters.toString()}`,
      { signal: signal ?? null }
    );
  }

  public getUser(
    userId: string,
    signal?: AbortSignal
  ): Promise<UserDetails> {
    return this.request<UserDetails>(
      `/api/users/${encodeURIComponent(userId)}`,
      { signal: signal ?? null }
    );
  }

  public createUser(
    command: CreateUserCommand,
    signal?: AbortSignal
  ): Promise<UserDetails> {
    return this.request<UserDetails>(
      "/api/users",
      {
        method: "POST",
        body: JSON.stringify(command),
        signal: signal ?? null
      }
    );
  }

  public updateUser(
    userId: string,
    command: UpdateUserCommand,
    signal?: AbortSignal
  ): Promise<UserDetails> {
    return this.request<UserDetails>(
      `/api/users/${encodeURIComponent(userId)}`,
      {
        method: "PUT",
        body: JSON.stringify(command),
        signal: signal ?? null
      }
    );
  }

  public activateUser(
    userId: string,
    signal?: AbortSignal
  ): Promise<UserDetails> {
    return this.postUserAction(
      userId,
      "activate",
      undefined,
      signal
    );
  }

  public deactivateUser(
    userId: string,
    signal?: AbortSignal
  ): Promise<UserDetails> {
    return this.postUserAction(
      userId,
      "deactivate",
      undefined,
      signal
    );
  }

  public unlockUser(
    userId: string,
    signal?: AbortSignal
  ): Promise<UserDetails> {
    return this.postUserAction(
      userId,
      "unlock",
      undefined,
      signal
    );
  }

  public resetUserPassword(
    userId: string,
    command: ResetUserPasswordCommand,
    signal?: AbortSignal
  ): Promise<UserDetails> {
    return this.postUserAction(
      userId,
      "reset-password",
      command,
      signal
    );
  }

  public assignUserRole(
    userId: string,
    roleId: string,
    signal?: AbortSignal
  ): Promise<UserDetails> {
    return this.postUserAction(
      userId,
      "roles",
      { roleId },
      signal
    );
  }

  public removeUserRole(
    userId: string,
    roleId: string,
    signal?: AbortSignal
  ): Promise<UserDetails> {
    return this.request<UserDetails>(
      `/api/users/${encodeURIComponent(userId)}/roles/${encodeURIComponent(roleId)}`,
      {
        method: "DELETE",
        signal: signal ?? null
      }
    );
  }

  public getRoles(
    query: RoleQuery | boolean = {},
    signal?: AbortSignal
  ): Promise<PagedResult<RoleListItem>> {
    const normalizedQuery: RoleQuery =
      typeof query === "boolean"
        ? { page: 1, pageSize: 200, includeInactive: query }
        : query;

    const parameters = new URLSearchParams({
      page: String(normalizedQuery.page ?? 1),
      pageSize: String(normalizedQuery.pageSize ?? 50),
      includeInactive: String(normalizedQuery.includeInactive ?? false)
    });

    if (normalizedQuery.search?.trim()) {
      parameters.set("search", normalizedQuery.search.trim());
    }

    return this.request<PagedResult<RoleListItem>>(
      `/api/roles?${parameters.toString()}`,
      { signal: signal ?? null }
    );
  }

  public getRole(roleId: string, signal?: AbortSignal): Promise<RoleDetails> {
    return this.request<RoleDetails>(`/api/roles/${encodeURIComponent(roleId)}`, { signal: signal ?? null });
  }

  public getPermissions(search?: string, signal?: AbortSignal): Promise<readonly PermissionListItem[]> {
    const parameters = new URLSearchParams();
    if (search?.trim()) parameters.set("search", search.trim());
    const suffix = parameters.size > 0 ? `?${parameters.toString()}` : "";
    return this.request<readonly PermissionListItem[]>(`/api/permissions${suffix}`, { signal: signal ?? null });
  }

  public createRole(command: CreateRoleCommand, signal?: AbortSignal): Promise<RoleDetails> {
    return this.request<RoleDetails>("/api/roles", { method: "POST", body: JSON.stringify(command), signal: signal ?? null });
  }

  public updateRole(roleId: string, command: UpdateRoleCommand, signal?: AbortSignal): Promise<RoleDetails> {
    return this.request<RoleDetails>(`/api/roles/${encodeURIComponent(roleId)}`, { method: "PUT", body: JSON.stringify(command), signal: signal ?? null });
  }

  public activateRole(roleId: string, signal?: AbortSignal): Promise<RoleDetails> { return this.postRoleAction(roleId, "activate", undefined, signal); }
  public deactivateRole(roleId: string, signal?: AbortSignal): Promise<RoleDetails> { return this.postRoleAction(roleId, "deactivate", undefined, signal); }
  public assignRolePermission(roleId: string, permissionId: string, signal?: AbortSignal): Promise<RoleDetails> { return this.postRoleAction(roleId, "permissions", { permissionId }, signal); }
  public removeRolePermission(roleId: string, permissionId: string, signal?: AbortSignal): Promise<RoleDetails> {
    return this.request<RoleDetails>(`/api/roles/${encodeURIComponent(roleId)}/permissions/${encodeURIComponent(permissionId)}`, { method: "DELETE", signal: signal ?? null });
  }

  public getAuditEvents(
    query: AuditQuery = {},
    signal?: AbortSignal
  ): Promise<PagedResult<AuditEventListItem>> {
    const parameters = new URLSearchParams({
      page: String(query.page ?? 1),
      pageSize: String(query.pageSize ?? 50)
    });

    for (const [name, value] of [
      ["eventType", query.eventType],
      ["entityType", query.entityType],
      ["entityId", query.entityId],
      ["actorUserId", query.actorUserId],
      ["correlationId", query.correlationId],
      ["occurredFromUtc", query.occurredFromUtc],
      ["occurredToUtc", query.occurredToUtc]
    ] as const) {
      if (value?.trim()) parameters.set(name, value.trim());
    }

    return this.request<PagedResult<AuditEventListItem>>(
      `/api/audit-events?${parameters.toString()}`,
      { signal: signal ?? null }
    );
  }

  private postRoleAction(roleId: string, action: string, body: unknown, signal?: AbortSignal): Promise<RoleDetails> {
    return this.request<RoleDetails>(`/api/roles/${encodeURIComponent(roleId)}/${action}`, { method: "POST", ...(body === undefined ? {} : { body: JSON.stringify(body) }), signal: signal ?? null });
  }

  private postUserAction(
    userId: string,
    action: string,
    body: unknown,
    signal?: AbortSignal
  ): Promise<UserDetails> {
    return this.request<UserDetails>(
      `/api/users/${encodeURIComponent(userId)}/${action}`,
      {
        method: "POST",
        ...(body === undefined
          ? {}
          : { body: JSON.stringify(body) }),
        signal: signal ?? null
      }
    );
  }

  private async request<T>(
    path: string,
    init: RequestInit,
    notifyUnauthorized = true
  ): Promise<T> {
    const headers = new Headers(init.headers);
    headers.set("Accept", "application/json");

    if (init.body !== undefined) {
      headers.set(
        "Content-Type",
        "application/json"
      );
    }

    const accessToken =
      this.options.getAccessToken?.();

    if (accessToken) {
      headers.set(
        "Authorization",
        `Bearer ${accessToken}`
      );
    }

    const response = await fetch(
      `${this.baseUrl}${path}`,
      {
        ...init,
        headers,
        credentials: "include"
      }
    );

    const contentType =
      response.headers.get("content-type") ?? "";

    const body = contentType.includes(
      "application/json"
    )
      ? await response.json()
      : await response.text();

    if (!response.ok) {
      if (
        response.status === 401 &&
        notifyUnauthorized
      ) {
        this.options.onUnauthorized?.();
      }

      throw new ApiError(
        `Request failed with HTTP ${response.status}.`,
        response.status,
        body
      );
    }

    return body as T;
  }
}
