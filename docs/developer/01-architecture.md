# Architecture

## How it fits together

```
 browser ──login──▶ PluginHost (shell) ──token exchange──▶ token of app-boilerplate
                       │  loads remoteEntry.js of each plugin container (Module Federation)
                       ├─ menu entry "Boilerplate" ──▶ boilerplate-client  exposes ./App
                       └─ viewer bar tab "Note"     ──▶ boilerplate-viewer exposes ./Viewer
                                                     both call boilerplate-server with that token
```

- The client is a **remote** of Module Federation. The PluginHost is the host: it fetches
  `remoteEntry.js` from the plugin's container, loads the exposed module and renders it as a React
  component inside its own React tree, router and auth context.
- The PluginHost learns about plugins from the labels of the running containers, which the
  AppOrchestrator reports to the PlatformConfig Server. There is no upload, no `interface.json` and no
  loader in the app.
- One container provides exactly one frontend: an **App** (menu entry and route) or a **Viewer**
  (a tab in the viewer bar). Both containers run the same image; the label `app.mfe.exposedModule`
  says which module each one is.

The frontend in detail: [Frontend](06-frontend.md).

## The server

The server of a gaeco app: .NET 10 minimal API, its own PostgreSQL, Kafka for everything it reads
from and writes into the platform. The rules are in
[modules, 2–6](https://github.com/gaeco-ekkodale/gaeco/blob/main/docs/developer/modules/README.md);
these pages say how the boilerplate follows them.

`Program.cs` holds one line per part; each registration is an extension method in the part's folder,
in the namespace `Gaeco.Boilerplate.Api`, so `Program.cs` needs no `using` per part.

| Part | Registration | Needs |
|---|---|---|
| `Platform/` | `AddPlatform()` → `KafkaSettings`, `UsePlatform()`, `MigrateDatabaseAsync()` | always |
| `Reading/` | `MapUseCases()` (the group `/api/use-cases/{useCaseId}` for the endpoints of the features) | one of the readers |
| `Reading/Projections/` | `AddGraphReadingWithProjections(kafka)` | either this |
| `Reading/Own/` | `AddGraphReadingOwn()` | or this |
| `Rights/` | `AddAccessRights(kafka)` | users read or write graph data |
| `Writing/` | `AddInboxWriting()` | the app writes graph data |
| `Progress/` | `AddProgressHub()`, `MapProgressHub()` | a UI shows the progress |
| `Notes/` | `MapNoteReading()`; `Notes/Writing/`: `AddNoteWriting()`, `MapNoteWriting()` | the example |

`Data/AppDb.cs` is partial: each part adds its tables in `AppDb.<Part>.cs` of its folder through a
partial method; a deleted part takes its tables along. The server migrates at start.

## Memory

- Read and write in chunks; never load a whole topic or table. Lists are capped (`MaxNotes`).
- Bounded Kafka buffers (`QueuedMaxMessagesKbytes`, `FetchMaxBytes`).
