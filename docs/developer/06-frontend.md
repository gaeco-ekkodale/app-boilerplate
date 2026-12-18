# The frontend: a plugin in the PluginHost

How the client becomes part of the gaeco shell. The platform rules are in
[modules, 5. UI and platform conventions](https://github.com/gaeco-ekkodale/gaeco/blob/main/docs/developer/modules/05-ui-and-platform-conventions.md)
and [7. Viewers](https://github.com/gaeco-ekkodale/gaeco/blob/main/docs/developer/modules/07-viewers.md).

How shell, App, Viewer and server fit together: [Architecture](01-architecture.md#how-it-fits-together).

## Module Federation

`Client/vite.config.ts`:

```ts
federation({
	name: 'boilerplate',                      // the slug; unique among the plugins
	filename: 'assets/remoteEntry.js',        // label app.mfe.entrypointPath
	exposes: { './App': './src/App.tsx', './Viewer': './src/Viewer.tsx' },   // label app.mfe.exposedModule
	shared: {                                 // one instance with the host
		react: { singleton: true },
		'react-dom': { singleton: true },
		'react-router-dom': { singleton: true },
		'react-oidc-context': { singleton: true },
	},
})
```

- **Shared singletons.** `react`, `react-dom`, `react-router-dom` and `react-oidc-context` come from the
  host, so the plugin uses the host's router and the auth context the host fills with the plugin's
  token. Keep their major versions in line with the PluginHost; everything else is bundled with the
  plugin.
- **Build output.** `npm run build` writes `dist/` with `assets/remoteEntry.js` and the chunks; nginx
  serves them with CORS (`docker/nginx.conf`), because the shell loads them from its own origin.
- **The exposed component** gets the props of the host and renders everything else itself: its theme,
  its query client, its snackbar (`App.tsx`, `Viewer.tsx`). Import the CSS there, so the plugin brings
  its styles along.

## App and Viewer: labels

```yaml
boilerplate-client:            # the App
  labels:
    app.client: "app-boilerplate"
    app.mfe.displayName: "Boilerplate"
    app.mfe.description: "Notes and threads on any node of the graph, as an example of a gaeco app"
    app.mfe.iconPath: "/boilerplate.svg"
    app.mfe.route: "${MOUNT_ROUTE}"
    app.mfe.entrypointPath: "/assets/remoteEntry.js"
    app.mfe.exposedModule: "App"

boilerplate-viewer:            # the Viewer, same image
  labels:
    app.client: "app-boilerplate"
    app.mfe.entrypointPath: "/assets/remoteEntry.js"
    app.mfe.exposedModule: "Viewer"
    app.mfe.viewer.title: "Notes"
    app.mfe.viewer.classifications: "*"                      # every classification
    app.mfe.viewer.indicator: "incoming:https://example.org/gaeco/boilerplate#isAbout"
```

- The plugin ids are `app-boilerplate/App` and `app-boilerplate/Viewer`; both get tokens of the same
  client.
- The App appears in the menu for everyone with the client role `user` (the group `Admin` has it).
- The Viewer appears as a tab of the viewer bar while a node of a listed classification is selected,
  next to any app. A trailing `*` matches a prefix; `app.mfe.viewer.formats: "pdf"` makes a format
  viewer, `app.mfe.viewer.indicator` and `app.mfe.viewer.keepMounted` are described in
  [modules, 7](https://github.com/gaeco-ekkodale/gaeco/blob/main/docs/developer/modules/07-viewers.md).

## Props

`src/plugin/props.ts` is a copy of the PluginHost's `Client/src/context/PluginProps.tsx`:

| Prop | Use |
|---|---|
| `selection` | The selected node `{ nodeId, classification, useCaseId }`, shared by the App and the viewers, mirrored in the URL (`?node=&classification=&useCase=&viewer=`). |
| `select(selection, { showViewers, viewer })` | Changes the selection; `showViewers` opens the viewer bar, `viewer` opens it on that plugin id. |
| `FileViewer`, `showFile` | Show a file in the viewer for its format, in the app or as a tab of the viewer bar. |
| `viewers` | The viewers the user may open, e.g. to mark nodes that have something for one. |
| `showSnackbar` | The host's notice; the plugin uses its own `notify` instead (below). |

- Read them defensively: `selection ?? null`, `select?.(…)`, `viewers ?? []`, so the plugin also runs
  standalone and in a PluginHost without a viewer bar.
- The App calls `select(…, { showViewers: true, viewer })` when the user clicks the node of a thread
  (`NotesPage.tsx`); `viewer` is its own Viewer, found in `viewers` by its indicator. It opens a note
  that another plugin selects.
- The Viewer shows `selection.nodeId`, of any classification, and calls `select` for a node the user
  clicks in it (the node of a thread in `ThreadView.tsx`); the App follows. Pass the `classification` whenever you know it: it decides which
  viewers fit.
- A viewer is plain: no header with the app name; it fills its tab.

## Token and calls to the server

- The user logs in once, at the shell. For each plugin the PluginHost exchanges the user's token for
  one of the plugin's client and provides it through `react-oidc-context`: `useAuth().user?.access_token`
  (`src/api/client.ts`). The plugin never logs in and does not know its client id.
- The host renews the token with the shell session; read it at each call, never keep it.
- The token names `app-boilerplate` in `aud` and carries the user's roles of it
  (`resource_access.app-boilerplate.roles`: `user`, and `editor` from the label
  `app.client.role.editor`). The server checks both.
- The plugin calls only its own server. For another server, add its client id to the label
  `app.client.audiences` of the plugin containers; the token then names it too.
- `src/api/client.ts`: errors are problem documents (RFC 9457) with a `detail`; a 503 with
  `Retry-After` (the server still reads what the answer needs) is asked again after that time, other
  refusals are shown.

## Routing

The App is mounted at its route (`app.mfe.route`, e.g. `/boilerplate`) inside the host's router: the
host renders it under `<route>/*`. The plugin shares the host's `react-router-dom` and uses relative
routes:

```tsx
<Routes>
	<Route index element={<NotesPage />} />           {/* /boilerplate */}
	<Route path=':nodeId' element={<NoteDetails />} /> {/* /boilerplate/<nodeId> */}
</Routes>
```

- Never wrap the App in a router of its own; `StandaloneApp.tsx` provides one for `npm run dev`.
- `Link` and `useNavigate` with relative paths stay under the route. Do not hard-code the route: an
  admin may change `MOUNT_ROUTE`.
- Leave the query parameters `node`, `classification`, `useCase` and `viewer` to the host; they carry
  the selection.
- The boilerplate's App has one page and no routes.

## Styling

- **Host colours.** The PluginHost sets `--app-color-primary`, `--app-color-secondary` and
  `--app-color-light` on `:root`. `src/index.css` maps them for Tailwind (`bg-primary`, `text-primary`,
  `ring-primary`, `bg-light`); `styles/muiThemes.ts` reads them at run time for MUI, with the host
  defaults as fallback. Never define the variables yourself and define no primary colours of your
  own; neutral greys and status colours may be fixed.
- **Buttons and greys** as in the core modules: `styles/buttons.ts`, `styles/neutrals.ts`.
- The page fills the plugin area (`h-full w-full`); scroll inside it.

## Notices and progress

- `notify({ severity, title, detail?, id?, action? })` from `features/progress/progressBoard` shows a
  notice in the plugin's snackbar; success and info close after 4 s, a warning after 8 s, an error
  stays until closed. It needs no hook, so it works in mutation callbacks.
- Every exposed module mounts `ConsumptionProgressSnackbar` at its root: the App and the Viewer both
  write, and it reads their data again once the server has read the change back. Their boxes stack
  with the host's and other plugins'. Without a server, a module mounts `<ProgressSnackbar />`.
- `features/ConsumptionProgress/` follows the server's hub `/hubs/progress` (WebSockets, no token):
  a line per stream while the server reads (use cases, notes, access rights) and, once a stream is
  through, a refetch of the queries that show it (`SOURCES`). That is how a written note appears
  without a reload.
- `features/progress/` is the same in every gaeco client; keep its files unchanged. No notification
  library, no MUI snackbar of your own, no `showSnackbar`. Leave out a success the progress line already
  shows.

## Data mesh in the UI

- Show your own data and what you project from topics anyway; here: the notes of the use case and
  their links, whoever wrote them.
- The consumer shows the consequences of a change, not the producer: the app does not show what
  other apps do with its notes.
- Link to other apps instead of copying their UI or asking their servers: select a node (`select`)
  and let the viewers and the user's apps show it.
- Show and enable only what the user's groups may read and write: the server answers
  `GET /notes/rights`, the editor makes the other fields read-only, and the server leaves them out of
  what it sends (`skipped`).

## Runtime configuration

The image is built once and configured per container:

- `env.d.ts` lists the variables: `ENV_SCHEMA` for the containers (`VITE_API_URL`), `DEV_ONLY_ENV_SCHEMA`
  for `npm run dev` (`VITE_KEYCLOAK_*`).
- The production build writes `VITE_API_URL_PLACEHOLDER` into the bundle (`vite.config.ts`, minified
  without the compress pass, which would rewrite it). `docker/docker-entrypoint.sh` checks the
  required variables at container start and replaces the placeholders with the container's
  environment (`docker-compose.yml`, `VITE_API_URL`).
- A new variable: add it to `ENV_SCHEMA` (null means required) and to both client services in the
  compose files.

## Standalone development

`npm run dev` starts `src/main.tsx` → `StandaloneApp.tsx`, which plays the PluginHost: it logs in
itself, wraps the App in a router and passes the props, with the App on the left and the Viewer in a
bar on the right. It needs a public Keycloak client of your own, e.g. `boilerplate-dev` with the
redirect `http://localhost:5384/*` and an audience mapper `app-boilerplate`
([standalone development](https://github.com/gaeco-ekkodale/gaeco/blob/main/docs/developer/keycloak/own-keycloak-client.md));
its id goes into `Client/.env`. The server runs from the IDE or in Docker (`VITE_API_URL`).

In the shell, rebuild the containers instead: `docker compose up --build boilerplate-client boilerplate-viewer`
in `_docker/`.

## Dependencies

- React, React Router and react-oidc-context: shared with the host (above).
- MUI with Emotion, Tailwind CSS 4 (`@tailwindcss/vite`), TanStack Query for server state,
  `@microsoft/signalr` for the progress hub, `@module-federation/vite`.
- Update them together with the core clients; a shared singleton must stay compatible with the
  PluginHost's version.
