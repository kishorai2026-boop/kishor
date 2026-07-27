import type {
  CurrentUser,
  HealthResponse,
  SystemInfo
} from "@noviq/rtg-contracts";

export interface ApiClientOptions {
  readonly baseUrl: string;
  readonly getAccessToken?: () => string | null;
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
    userName: string,
    password: string,
    signal?: AbortSignal
  ): Promise<CurrentUser> {
    return this.request<CurrentUser>(
      "/api/auth/login",
      {
        method: "POST",
        body: JSON.stringify({
          userName,
          password
        }),
        signal: signal ?? null
      }
    );
  }

  private async request<T>(
    path: string,
    init: RequestInit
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
      throw new ApiError(
        `Request failed with HTTP ${response.status}.`,
        response.status,
        body
      );
    }

    return body as T;
  }
}
