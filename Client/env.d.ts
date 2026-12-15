// The variables of the plugin. Those in ENV_SCHEMA are set per container (docker-compose.yml) and
// replaced at start by docker/docker-entrypoint.sh; null means required. Those in
// DEV_ONLY_ENV_SCHEMA only serve `npm run dev` (StandaloneApp) and come from .env.
export const ENV_SCHEMA = {
  VITE_API_URL: null,
} as const

export const DEV_ONLY_ENV_SCHEMA = {
  VITE_KEYCLOAK_AUTHORITY: null,
  VITE_KEYCLOAK_CLIENT_ID: null,
} as const

export const ENV_KEYS = Object.keys(ENV_SCHEMA) as Array<keyof typeof ENV_SCHEMA>

type GeneratedEnv = {
  readonly [K in keyof typeof ENV_SCHEMA]: string
} & {
  readonly [K in keyof typeof DEV_ONLY_ENV_SCHEMA]: string
}

declare global {
  // eslint-disable-next-line @typescript-eslint/no-empty-object-type
  interface ImportMetaEnv extends GeneratedEnv {}
  interface ImportMeta {
    readonly env: ImportMetaEnv
  }
}
