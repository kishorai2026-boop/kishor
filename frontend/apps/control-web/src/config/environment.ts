function requiredUrl(
  value: string | undefined,
  fallback: string
): string {
  const resolved = value?.trim() || fallback;
  return resolved.replace(/\/+$/, "");
}

export const environment = {
  apiBaseUrl: requiredUrl(
    import.meta.env.VITE_NOVIQ_API_BASE_URL,
    "http://localhost:5109"
  ),
  controlHubUrl: requiredUrl(
    import.meta.env.VITE_NOVIQ_CONTROL_HUB_URL,
    "http://localhost:5109/hubs/control"
  )
} as const;
