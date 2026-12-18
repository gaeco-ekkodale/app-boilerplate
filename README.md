<div align="center">
  <img src="https://raw.githubusercontent.com/gaeco-ekkodale/.github/main/assets/gaeco_logo_horizontal_color.png" width="200" alt="gaeco logo">

  # app-boilerplate

  <em>Template and guide for a gaeco app: server, App and Viewer in the shell, and its model.</em>

  [![License](https://img.shields.io/badge/license-fair--code-blue.svg)](LICENSE.md)
  [![Version](https://img.shields.io/github/v/release/gaeco-ekkodale/app-boilerplate)](../../releases)

  [gaeco-ekkodale Organization](https://github.com/gaeco-ekkodale) · [All Repos](https://github.com/orgs/gaeco-ekkodale/repositories)
</div>

---

gaeco (Graphs for Architecture, Engineering, Construction, Operations) is an event-driven microservice platform for BIM data management. It translates external building-industry standards (IFC, IBPDI, Brick Schema, ASHRAE 223 and others) into a shared, versioned classification and relationship model (Guideline + Ontology) and exposes consistent, graph-based building data (Instance) across use cases and departments — without forcing every consumer onto one rigid schema. Built for organizations managing building/portfolio data across disconnected departmental systems (construction, facilities management, leasing, accounting) that need automatic, reliable data propagation instead of manual, error-prone hand-offs.

> This project is licensed under the [Source Available](LICENSE.md). Source code is viewable and usable; commercial use is restricted.

# gaeco app boilerplate

The template and the guide for a complete gaeco app: a server that reads the graph of its use cases
and writes into its inbox, an **App** in the shell's menu, a **Viewer** in the viewer bar, and the
app's model, packed for the AppOrchestrator. The example is a notes app: notes on any node of the
graph, each a thread whose replies the app keeps in its own database. Copy the repository,
rename it (step 1) and delete the parts you don't need
([Remove what you don't need](#remove-what-you-dont-need)).

The platform rules are in the guide
[Building gaeco apps](https://github.com/gaeco-ekkodale/gaeco/blob/main/docs/developer/modules/README.md)
(below: *modules*). This repository implements them:

| Guide | What |
|---|---|
| [docs/developer/](docs/developer/README.md) | The developer guide, one page per topic: |
| [01 Architecture](docs/developer/01-architecture.md) | How shell, App, Viewer and server fit together; the server's parts, memory. |
| [02 Interfaces](docs/developer/02-interfaces.md) | Assigned use cases, the two ways of reading, rights, writing, links, progress. |
| [03 Data model](docs/developer/03-data-model.md) | The model and the app's database. |
| [04 Configuration](docs/developer/04-configuration.md) | Identity and Kafka login, logging; the package for the AppOrchestrator: labels, environment. |
| [05 Development](docs/developer/05-development.md) | Running locally, tests, pack and check, pipelines. |
| [06 Frontend](docs/developer/06-frontend.md) | How the plugin works in the PluginHost: Module Federation, App and Viewer, props, token, routing, styling, notices, runtime configuration, standalone development. |
| [docs/user/](docs/user/README.md) | What a user sees of the sample app. |
| [Rules and where they are](#rules-and-where-they-are) | Each platform rule, in code or in the docs. |

## Structure

Each part is a folder. On the server each part registers itself with one line in `Program.cs` and
brings its tables in an `AppDb.<Part>.cs` of its own folder.

```
Server/Api/
  Program.cs                one line per part
  Platform/                 identity, Kafka login, database, user login, CORS       AddPlatform
  Reading/                  the contract IGraphFeed + IGraphReader, assigned use cases, GET /api/use-cases
    Projections/            reading with the projection packages                     AddGraphReadingWithProjections
    Own/                    reading with the plain Kafka client                      AddGraphReadingOwn
  Rights/                   what users and use cases may read and write              AddAccessRights
  Writing/                  the inbox writer                                         AddInboxWriting
  Progress/                 the progress hub /hubs/progress                          AddProgressHub, MapProgressHub
  Notes/                    the example: threads, replies, notes of a node           MapNoteReading
    Writing/                the example: notes, replies, edits, samples when allowed AddNoteWriting, MapNoteWriting
  Data/                     AppDb (partial) and the migrations
Server/Api.Tests/           one folder per part, like the server
Client/src/
  App.tsx, Viewer.tsx       the two exposed modules (label app.mfe.exposedModule)
  StandaloneApp.tsx         npm run dev: plays the PluginHost
  plugin/props.ts           the props of the PluginHost
  api/                      calls to the own server, the assigned use cases
  features/notes/           the example: overview page, viewer, threads, reading
    write/                  the example: writing (new note, reply, edit, delete, samples)
  features/useCases/        the use case picker
  features/ConsumptionProgress/, features/progress/   progress snackbar and notices
  styles/                   MUI theme on the host colours, buttons, greys
_docker/                    the package: manifest, compose, env schema, model under gaeco/
build/, _pipeline/          the CI build, not part of the public repository
start.bat                   runs the app next to the local gaeco stack
```

## 1. Choose the name

The app's name is `app-boilerplate`, its slug `boilerplate`
([modules, 1](https://github.com/gaeco-ekkodale/gaeco/blob/main/docs/developer/modules/01-setting-up-an-app.md)).
The name is the package id, the label `app.client` and the Keycloak client; the inbox
`ekkodale.gaeco.graph.inbox.app-boilerplate`, the consumer groups and the transactional id
`app-boilerplate.*` follow from it. The slug names services, images and the federation. The server
takes the name from `KEYCLOAK_CLIENT_ID`; nothing in its code names it.

To rename, replace `boilerplate` (lowercase letters, digits, single `-`) everywhere:

```bash
git grep -il boilerplate
```

| Where | What |
|---|---|
| `_docker/docker-compose.yml` | `app.client` of all three services, `KEYCLOAK_CLIENT_ID`, service and image names, `BOILERPLATE_*` variables |
| `_docker/.env.schema*.yaml`, `.env.example`, `docker-compose.override.yml` | the variables |
| `_docker/manifest.yaml` | `packageId`, `name` |
| `Server/Api/appsettings.Development.json` | `KEYCLOAK_CLIENT_ID` |
| `Client/vite.config.ts`, `Client/package.json` | the federation `name`, the npm name |
| `_pipeline/*.yml`, `build/Build.cs` (CI build, if present) | `name` and `slug`; the image names follow from the slug |
| `Directory.Build.props`, `Server/` | the module `Boilerplate`: assemblies and namespaces `Gaeco.Boilerplate.*`, `Gaeco.Boilerplate.sln` |

Then replace the model namespace `https://example.org/gaeco/boilerplate#` with your own (step 2).

## 2. Adapt the model

`_docker/gaeco/` holds what the app brings into gaeco, only `*.ttl` and `*.guideline`, each declared
under `packageFiles` in `_docker/manifest.yaml`:

- `boilerplate.guideline`: the classification `…#Note` with the properties `…#title`, `…#text`,
  `…#author` and `…#created`. The graph records neither who wrote a node nor when, so the app writes
  both. Edit it with the Guideline Editor.
- `boilerplate.ttl`: the ontology, with the class `Note` and the relation `isAbout`, from a note to
  the node it is written on (range `owl:Thing`: a node of any class).

The replies are not in the model: the app keeps them in its database (`Notes/Reply.cs`), so the graph
holds one node per thread and other apps show the thread through the viewer.

The identifiers are used in three places; keep them alike: `Server/Api/Notes/Model.cs`,
`Client/src/features/notes/notesApi.ts` and the label `app.mfe.viewer.indicator` of
`boilerplate-viewer`. When the AppOrchestrator installs the package, the platform checks and imports
the files, owned by the package; locally `start.bat` uploads them the same way. The router rejects a
classification no guideline defines and a relation the ontologies do not allow.

## 3. Run it locally

1. Start the gaeco platform
   ([quick start](https://github.com/gaeco-ekkodale/gaeco#quick-start)).
   The PlatformConfig Server and the PluginHost run in local mode.
2. Copy `_docker/nuget.config.example` to `_docker/nuget.config` (git-ignored) and enter a GitHub
   token with `read:packages`: the server image restores the `Gaeco.*` packages from GitHub Packages
   with it. For `dotnet build` outside Docker, copy `Server/nuget.config.example` to
   `Server/nuget.config` and set the token as its comment shows.
3. Run `start.bat` from the repository root; modes and channels are in
   [docs/developer/05-development.md](docs/developer/05-development.md#running-locally). Once a container is up, the PlatformConfig
   Server creates the client `app-boilerplate` with the dev secret of `.env`, its role `editor`, the
   Kafka rights and the inbox. The App appears in the menu for the group `Admin`.
4. Give the app something to work on. An admin creates a use case (Use Cases), assigns it to the app
   (Platform Config) and gives a user group the rights on the classification `Note` in it (Access
   rights). Apps create none of these.
5. Select a node in another app, e.g. a building in the Instances, and open the tab **Notes** of the
   viewer bar: write a note on it and reply. A note created as a node in the Instances is filled in
   right there: the viewer asks for its title and text.
6. Open **Boilerplate**: the overview of all threads of the use case, with a search. Open a thread to
   read and reply; a click on its node selects it. **Add samples** (the sparkle icon) asks for the app's sample notes, written on a node of the use case:
   they are sent once the use case may write notes, with the properties it may write, and again when
   that changes.

Batches, rejections and conflicts show in the plugin **Event Router**. More checks:
[modules, 1, "Check it"](https://github.com/gaeco-ekkodale/gaeco/blob/main/docs/developer/modules/01-setting-up-an-app.md).

Server and client alone:

```bash
cd Server && dotnet run --project Api        # http://localhost:5380, appsettings.Development.json
cd Server && dotnet test Gaeco.Boilerplate.sln
cd Client && npm install && npm run dev       # standalone on http://localhost:5384
cd Client && npm run build && npm run lint && npm test
```

The CI build (`build/`, `_pipeline/`) is not part of the public repository:
[docs/developer/05-development.md](docs/developer/05-development.md#pipelines).

## Remove what you don't need

Pick the rows that apply. After a change of the server's tables, recreate the migrations of a new app:
in `Server/`, `rm -r Api/Data/Migrations`, `dotnet tool restore`,
`dotnet ef migrations add InitialCreate --project Api --output-dir Data/Migrations`. An app that runs
somewhere adds a migration instead.

| You don't need | Delete | Change |
|---|---|---|
| **The backend** (an MFE only) | `Server/`; `Client/src/api/`, `features/notes/`, `features/useCases/`, `features/ConsumptionProgress/`; `Directory.Build.props` | CI build, if present: `build/Build.cs`: `IServerBuild`, `ServerProject`, the default target; `.nuke/parameters.json`: `Solution`; `_pipeline/*.yml`: `server`. Compose: the services `boilerplate-server` and `boilerplate-postgres` (also in the override), `VITE_API_URL` of the clients, the networks `internal` and `traefik-proxy`, the secret `nugetconfig`. Env (`.env.example`, both schemas): `BOILERPLATE_SERVER_*`, `BOILERPLATE_POSTGRES_*`, `KAFKA_ADDRESS`, `KEYCLOAK_*`, `TRAEFIK_NETWORK`. Client: your page in `App.tsx`/`Viewer.tsx` with `<ProgressSnackbar />`, `VITE_API_URL` in `env.d.ts`. `_docker/nuget.config.example`. |
| **The UI** (a backend only) | `Client/`; `Server/Api/Progress/` | CI build, if present: `build/Build.cs`: `IClientBuild`, `ClientDockerfile`; `_pipeline/*.yml`: `client`. Compose: the services `boilerplate-client` and `boilerplate-viewer` (also in the override). Env: `MOUNT_ROUTE`, `BOILERPLATE_CLIENT_*`, `BOILERPLATE_VIEWER_OUTERPORT`. `Program.cs`: `AddProgressHub()`, `MapProgressHub()`. `Notes/` only if other servers call it (their `app.client.audiences`). |
| **Writing** (a graph consumer only) | `Server/Api/Writing/`, `Notes/Writing/`, `Server/Api.Tests/Writing/`, `Api.Tests/Notes/SamplesTests.cs`; `Client/src/features/notes/write/` | `Program.cs`: `AddInboxWriting()`, `AddNoteWriting()`, `MapNoteWriting()`. Recreate the migrations. Compose: the labels `app.client.inbox` and `app.client.role.editor`. `NotesPage.tsx`: `SampleActions`, `DeleteNote`; `NoteViewer.tsx`: `NoteComposer`; `ThreadView.tsx`: `NoteMenu`, `NoteEditor`, `ReplyMenu`, `ReplyEditor`, `ReplyBox`; their import of `./write`. With no model of its own: `_docker/gaeco/` and `packageFiles`. |
| **The Viewer** (the App only) | `Client/src/Viewer.tsx`, `features/notes/NoteViewer.tsx` | `vite.config.ts`: `'./Viewer'`. Compose: the service `boilerplate-viewer` (also in the override). Env: `BOILERPLATE_VIEWER_OUTERPORT`. `StandaloneApp.tsx`: the `<aside>` with the Viewer. |
| **The App** (the Viewer only) | `Client/src/App.tsx`, `features/notes/NotesPage.tsx`, `features/useCases/` | `vite.config.ts`: `'./App'`. Compose: the service `boilerplate-client` (also in the override). Env: `MOUNT_ROUTE`, `BOILERPLATE_CLIENT_OUTERPORT`. `StandaloneApp.tsx`: the selection from the URL (`?node=…&classification=…&useCase=…`) instead of the App. |
| **Reading with the packages** (read yourself) | `Server/Api/Reading/Projections/` | `Program.cs`: delete `AddGraphReadingWithProjections(kafka)`, uncomment `AddGraphReadingOwn()`. `Api.csproj` and `Directory.Packages.props`: `Gaeco.Graph.Projection`, `Gaeco.UseCase.Projection`. Recreate the migrations. |
| **Reading yourself** (the packages) | `Server/Api/Reading/Own/`, `Server/Api.Tests/Reading/Own/` | `Program.cs`: the commented `AddGraphReadingOwn()`. `Api.csproj` and `Directory.Packages.props`: `Gaeco.UseCase.Contracts`. Recreate the migrations. |
| **The example** (your own feature) | `Server/Api/Notes/`, `Server/Api.Tests/Notes/`; `Client/src/features/notes/` | `Program.cs`: the note lines. `App.tsx`, `Viewer.tsx`: your components. `ConsumptionProgressSnackbar.tsx`: the query keys it refetches. `_docker/gaeco/`: your model. |

`Rights/` stays as long as users read or write graph data through the app: the app shows and lets
them edit only what their groups may. `Platform/` and `Reading/` (the contract) stay with every
backend.

## Rules and where they are

| Rule | Where |
|---|---|
| One Keycloak client `app-<slug>` per app in the label `app.client`, `app.client.secret` for a backend; the platform registers it from the labels | `_docker/docker-compose.yml`, `Platform/KafkaSettings.cs`; [docs/developer/04-configuration.md](docs/developer/04-configuration.md#labels) |
| Kafka: `KAFKA_ADDRESS`, SASL/OAUTHBEARER with the client and scope `kafka` | `Platform/KafkaSettings.cs` |
| Kafka logs its connection state, not each event | `Platform/KafkaConnectionLog.cs` |
| Assigned use cases only: 503 while not listed, 403 otherwise; withdrawn means hidden | `Reading/AssignedUseCases.cs`, `AssignedUseCaseFilter.cs`, `UseCaseEndpoints.cs`; client `api/useCases.ts`, `features/useCases/` |
| Reading with the projection packages, or yourself with the plain Kafka client, behind one interface | `Reading/IGraphReader.cs`, `Reading/Projections/`, `Reading/Own/`; [docs/developer/02-interfaces.md](docs/developer/02-interfaces.md#reading) |
| Read position and topic id in the app's database, no shared Kafka package | `Reading/Own/OwnGraphConsumer.cs`, `OwnGraphStore.cs` |
| Absent only once read to the end | `Notes/NoteReadEndpoints.cs`, `Notes/NoteAccess.cs`, `Notes/Writing/SamplePublisher.cs` |
| Idle is event-driven: no timer, no database query | `Reading/Own/`, `Progress/ProgressBroadcastWorker.cs`, `Notes/Writing/SamplePublisher.cs` |
| The user sees and edits only what the user's groups may; the router checks only the use case | `Rights/Permissions.cs`, `Notes/NoteAccess.cs`, client `features/notes/write/NoteEditor.tsx` |
| Write only into an assigned use case with Write on the classification and every property sent | `Reading/AssignedUseCaseFilter.cs`, `Notes/Writing/NoteWriteEndpoints.cs`, `SamplePublisher.cs` |
| Send only writable properties; send pending data again when rights or the assignment arrive | `Notes/Writing/SamplePublisher.cs`, `Samples.cs`, `Rights/RightsFeed.cs` |
| Snapshot batch complete, change batch only the changes; withdraw own statements, archive to end a node for everyone | `Writing/GraphWriter.cs`, `Notes/Writing/` (Remove samples, `DELETE …/notes/{id}`) |
| One transaction per batch, fixed `transactional.id` | `Writing/GraphWriter.cs` |
| Relations live in the graph: written as the app's statement, read from the use case whoever wrote them, both directions | `Notes/Writing/NoteWriteEndpoints.cs`, `IGraphReader.LinksAsync`, `RelationsAsync` |
| A note and its relation in one change batch: both or neither | `Notes/Writing/NoteWriteEndpoints.cs` (`POST …/nodes/{id}/notes`) |
| Data only the app needs stays in its database, not in the graph: the replies | `Notes/Reply.cs`, `Notes/AppDb.Notes.cs`, `NoteReadEndpoints.cs`, `Notes/Writing/NoteWriteEndpoints.cs` |
| The user sees a node only with Read on its classification, also at the other end of a relation | `Notes/NoteAccess.cs` (`ClassificationRights`), `NoteReadEndpoints.cs` |
| A viewer for every classification marks the nodes it has something for | `_docker/docker-compose.yml` (`app.mfe.viewer.indicator`), client `NotesPage.tsx` |
| A write is done once read back: `BatchApplied`, `CausedBy` | `IGraphReader.BatchAsync`, `GET …/batches/{batchId}` |
| Progress hub `/hubs/progress`, `ProgressChanged`, anonymous, at most every 500 ms | `Progress/`, `Platform/IProgressSource.cs`; client `features/ConsumptionProgress/` |
| Own data and projections only, consequences with the consumer, other apps only linked | [docs/developer/06-frontend.md](docs/developer/06-frontend.md#data-mesh-in-the-ui) |
| Host colours `--app-color-*`, no primary colours of your own | `Client/src/index.css`, `styles/muiThemes.ts` |
| Module Federation with the PluginHost: App and Viewer, props, standalone | `Client/vite.config.ts`, `App.tsx`, `Viewer.tsx`, `StandaloneApp.tsx`; [docs/developer/06-frontend.md](docs/developer/06-frontend.md) |
| Memory: chunks, bounded buffers | `Reading/Own/OwnGraphConsumer.cs` |
| `restart: unless-stopped`, bind mounts under `${VOLUME_BASE_PATH}` | `_docker/docker-compose.yml` |
