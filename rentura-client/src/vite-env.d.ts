/// <reference types="vite/client" />

interface ImportMetaEnv {
  readonly VITE_API_URL?: string
  readonly VITE_SHOW_DEMO_CREDENTIALS?: string
  readonly VITE_DEMO_OWNER_EMAIL?: string
  readonly VITE_DEMO_OWNER_PASSWORD?: string
  readonly VITE_DEMO_TENANT_EMAIL?: string
  readonly VITE_DEMO_TENANT_PASSWORD?: string
}

interface ImportMeta {
  readonly env: ImportMetaEnv
}
