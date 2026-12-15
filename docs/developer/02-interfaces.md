# Interfaces

How the server reads, checks rights, writes and reports progress. Identity and the Kafka login:
[Configuration](04-configuration.md#identity-and-kafka-login).

## Assigned use cases

The app reads and writes only the use cases an admin assigned to it
([modules, 5, "Assigned use cases"](https://github.com/gaeco-ekkodale/gaeco/blob/main/docs/developer/modules/05-ui-and-platform-conventions.md)).
The broker shows the app's login only the state topics of those use cases; both readers learn the set
from what they are allowed to read.

- `GET /api/use-cases` answers `{ listed, useCases: [{ id, name }] }`.
- Every route under `/api/use-cases/{useCaseId}` runs only for an assigned use case
  (`Reading/AssignedUseCaseFilter.cs`): 503 with `Retry-After` while the set is not yet known, 403 for
  one not assigned. A withdrawn use case is hidden at once; its rows may stay in the tables.

## Reading

Both readers implement the same two interfaces (`Reading/IGraphReader.cs`), so features do not know
which one runs:

- `IGraphFeed` (singleton): the assigned use cases, whether a use case is read to its end
  (`IsCaughtUp`), and `Changed`.
- `IGraphReader` (scoped): use case names, the nodes of a classification, one node, the links of a node
  in both directions (`GraphLink.Outgoing`), and an applied batch with its conflicts.

Keep one line in `Program.cs` and delete the other folder ([README](../../README.md#remove-what-you-dont-need)).

| | `Reading/Projections/` | `Reading/Own/` |
|---|---|---|
| How | `Gaeco.UseCase.Projection` and `Gaeco.Graph.Projection` write tables in the app's database | `OwnGraphConsumer` reads with the plain Kafka client, `OwnGraphStore` writes the app's own tables |
| Tables | `usecase_*`, `graph_*`, as the packages define them | `own_*`, as you need them |
| Choose it | the default: the packages handle start positions, rebuilds, retention and progress | you need another shape of data, or only part of it, and want to own the reading |
| Read position | in the packages' tables | `own_checkpoint`: position, topic id and generation per topic, saved with the rows |

Rules for reading yourself
([modules, 3](https://github.com/gaeco-ekkodale/gaeco/blob/main/docs/developer/modules/03-reading.md),
"Reading profiles": Robust), all in `Reading/Own/`:

- **Position in the app's database**, in the same transaction as the rows. The consumer group's offset
  is for monitoring only. Each save is conditional on the position the chunk started from, so two
  instances cannot both apply a chunk.
- **Topic id.** A topic recreated under the same name has another id: read it anew. So is a position
  outside the partition, a missing one, or unread messages older than the tombstone retention
  (`ReadAnewBecause`). A rebuild writes a new generation; the old rows stay readable until it is done,
  and an empty topic never replaces data.
- **Compacted topics.** Each message is the full state of its key; a tombstone deletes it. A deleted
  use case takes its rows along.
- **Transactions.** `read_committed`; positions move past commit markers and aborted messages.
- **Memory.** Chunks of at most 2000 messages or 16 MB per transaction, bounded fetch buffers.
- **Idle.** The reader waits in Kafka's fetch; no timer, no query. A use case assigned later shows up
  through the pattern subscription (topic list checked every 30 s).
- **Errors.** Restart with backoff (1 s to 1 min), logged once per state.
- No shared Kafka package: the plain Confluent client and the contracts (`Gaeco.Graph.Contracts`,
  `Gaeco.UseCase.Contracts`) for the topic names and the JSON.

More platform data (guidelines, ontologies) comes from further projection packages
([modules, 4](https://github.com/gaeco-ekkodale/gaeco/blob/main/docs/developer/modules/04-service-topics.md));
never from another app's API.

### Absent only once read to the end

A node, a right or a use case missing from the tables is absent only when the topic is read to its
end. Before that, answer 503 with `Retry-After` (`UseCaseEndpoints.NotReadYet`); the client asks again
(`Client/src/api/client.ts`). Examples: `GET …/notes/{nodeId}` (404 only when caught up), every
endpoint that needs the user's rights (`NoteAccess.OfUserAsync`).

## Rights

The router checks only the rights of the use case (all its groups together). The app checks the user
([modules, 4](https://github.com/gaeco-ekkodale/gaeco/blob/main/docs/developer/modules/04-service-topics.md)):

- `Rights/Permissions.cs` with `Gaeco.Access.Projection`: `OfUserAsync` (the user's groups from the
  claim `groups`) and `OfUseCaseAsync` (all groups of the use case, for what the app writes on its own),
  both as `PropertyRights(Readable, Writable)` for a classification.
- Reading: the user sees only notes whose classification a group may read, and only readable
  properties (`NoteAccess.ToDto`); links only to nodes whose classification the user may read.
- Writing: Write on the classification and on every property sent; other properties are left out and
  reported as `skipped`. `GET …/notes/rights` tells the client what to enable.
- `Rights/RightsFeed.cs`: `CaughtUp`, and `RightsChanged` once the access topic is read to its end
  after a change: what waits for rights listens to it.

## Writing

Only into the inbox, with `Writing/GraphWriter.cs`
([modules, 2](https://github.com/gaeco-ekkodale/gaeco/blob/main/docs/developer/modules/02-writing-graph-data.md)):
a producer with a fixed `transactional.id` (`app-boilerplate.writer`), one Kafka transaction per call,
CloudEvents headers, the key from `GraphKeys.ForInbox`.

| Call | When | Example |
|---|---|---|
| `SendChangeAsync` | one change of a user, e.g. an edit with `BasedOn` (the version read); done once the node's `CausedBy` is the returned `ce_id` | `PUT …/notes/{id}` |
| `SendChangeBatchAsync` | changes that belong together, all or nothing; withdraws nothing | |
| `SendSnapshotAsync` | the complete state of one source (`source`): what it leaves out is withdrawn, an empty snapshot removes the source | `SamplePublisher` |

- **Only an assigned use case** (the route filter) and only with the rights (above). The router
  rejects a batch whose use case lacks a right; the app does not send what it knows will be rejected.
- **Only writable properties.** Leave the others out instead of sending them: a single property
  without Write rejects the whole node.
- **Send again when allowed.** Data that waits for rights or an assignment is kept in the app
  (`sample_request`) and sent when `IGraphFeed.Changed` or `RightsFeed.RightsChanged` says the
  situation changed, not on a timer (`Notes/Writing/SamplePublisher.cs`). It sends again when the set
  of writable properties changes, and retries with backoff only after a failure.
- **Withdraw your own statements** with `NodeDeleted` and `RelationDeleted` (`DELETE …/notes/{id}`,
  `DELETE …/links/{objectId}`): the node stays while another source knows it. To end a node for
  everyone, archive it instead (`"Status": "Archived"`;
  [modules, 2, "Withdraw or archive"](https://github.com/gaeco-ekkodale/gaeco/blob/main/docs/developer/modules/02-writing-graph-data.md)).
- **Done means read back.** A batch is applied once `IGraphReader.BatchAsync` finds it, with its
  conflicts (`GET …/batches/{batchId}`); the router's rejections show in the plugin Event Router.

## Links

Relations live in the graph, not in the app's tables:

- Write your own as `RelationUpserted` (`POST …/notes/{id}/links`, the predicate `follows` of the
  ontology). The router needs Read on both ends and Write on one.
- Read all relations of a node in the use case, whoever wrote them (another app, the Instance Service),
  outgoing and incoming: `IGraphReader.LinksAsync`, `GET …/notes/{id}/links`. The client selects the
  other end, and its viewer shows it.

## Progress

`/hubs/progress` sends `ProgressChanged` with one entry per stream (`useCases`, `graph`, `rights`): read
position, end, caught up
([modules, 5](https://github.com/gaeco-ekkodale/gaeco/blob/main/docs/developer/modules/05-ui-and-platform-conventions.md)).
Each reader adds its streams as an `IProgressSource` (`Platform/IProgressSource.cs`);
`ProgressBroadcastWorker` sends on change, at most every 500 ms, never on a timer. The hub is anonymous
for now: it carries no data.
