/// <reference types="vite/client" />

interface ImportMetaEnv {
  readonly VITE_NOVIQ_API_BASE_URL?: string;
  readonly VITE_NOVIQ_CONTROL_HUB_URL?: string;
  readonly VITE_NOVIQ_RENDERER_HUB_URL?: string;
}

interface ImportMeta {
  readonly env: ImportMetaEnv;
}