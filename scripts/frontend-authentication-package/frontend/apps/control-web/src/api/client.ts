import { NoviqApiClient } from "@noviq/api-client";
import { environment } from "../config/environment";
import {
  clearAuthentication,
  getAccessToken
} from "../auth/tokenStorage";

export const apiClient = new NoviqApiClient({
  baseUrl: environment.apiBaseUrl,
  getAccessToken,
  onUnauthorized: clearAuthentication
});
