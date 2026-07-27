import { NoviqApiClient } from "@noviq/api-client";
import { environment } from "../config/environment";

export const apiClient = new NoviqApiClient({
  baseUrl: environment.apiBaseUrl
});
