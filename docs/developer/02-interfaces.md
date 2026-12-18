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
  in both directions (`GraphLink.Outgoing`), the relations of one predicate, and an applied batch with
  its conflicts.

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
  properties (`NoteAccess.ToDto`); a node at the other end of a relation only if the user may read
  its classification (`ClassificationRights`). A note is written only on a node the user may read.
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
| `SendChangeAsync` | one change of a user, e.g. an edit with `BasedOn` (the version read); done once the node's `CausedBy` is the returned `ce_id` | `PUT …/notes/{id}`; `DELETE …/notes/{id}` archives with `Status` |
| `SendChangeBatchAsync` | changes that belong together, all or nothing; withdraws only what it names | a note and its `isAbout` (`POST …/nodes/{id}/notes`) |
| `SendSnapshotAsync` | the complete state of one source (`source`): what it leaves out is withdrawn, an empty snapshot removes the source | `SamplePublisher` |

- **Only an assigned use case** (the route filter) and only with the rights (above). The router
  rejects a batch whose use case lacks a right; the app does not send what it knows will be rejected.
- **Only writable properties.** Leave the others out instead of sending them: a single property
  without Write rejects the whole node.
- **Send again when allowed.** Data that waits for rights or an assignment is kept in the app
  (`sample_request`, with the node the samples are written on, chosen when they are asked for) and
  sent when `IGraphFeed.Changed` or `RightsFeed.RightsChanged` says the
  situation changed, not on a timer (`Notes/Writing/SamplePublisher.cs`). It sends again when the set
  of writable properties changes, and retries with backoff only after a failure.
- **Withdraw or archive.** `NodeDeleted` and `RelationDeleted`, or an empty snapshot, withdraw only
  what the app said: the node stays while another source knows it. Remove samples withdraws the
  source `samples` that way. Deleting a note (`DELETE …/notes/{id}`) ends it for everyone, also one
  created in the Instances: the app archives it (`"Status": "Archived"`) and deletes its replies
  ([modules, 2, "Withdraw or archive"](https://github.com/gaeco-ekkodale/gaeco/blob/main/docs/developer/modules/02-writing-graph-data.md)).
- **What the graph does not record, the app writes.** The graph keeps no author and no time of a
  node; a note carries `author` (the token's `name`) and `created` as properties.
- **Done means read back.** A batch is applied once `IGraphReader.BatchAsync` finds it, with its
  conflicts (`GET …/batches/{batchId}`); the router's rejections show in the plugin Event Router.

## Notes on any node

The notes and their relations live in the graph; the replies stay in the app:

- A note is written on a node of any classification: `isAbout` has the range `owl:Thing`, which the
  router accepts for every class. The router needs Read on both ends and Write on one; the app also
  checks that the user may read the node.
- A thread is one note in the graph. Its replies are the app's own data in the table `reply`: other
  apps see one node per thread and show the thread through the viewer. Whoever may read notes in the
  use case reads the replies; whoever also has the role `editor` replies; only the author edits or
  deletes a reply (`…/notes/{id}/replies`). A note is the same in every use case, so is its thread.
- Read with `IGraphReader`: the threads of a node are its incoming `isAbout` (`GET …/nodes/{id}/notes`),
  the overview takes all `isAbout` of the use case at once (`RelationsAsync`, `GET …/notes`), whoever
  wrote them: the app, or a user in the Instances who created a note on a node.
- A note created in another app starts without values. The viewer asks for title and text; the edit
  (`PUT …/notes/{id}`) adds `author` and `created` when the note has no author.
- A note deleted by another app leaves its replies in the table; no read shows them.
- A node's name: the guideline does not mark which property names a classification, so
  `Notes/NodeNames.cs` takes a readable property whose identifier ends in `name`, as the Instance
  Service does.

## Progress

`/hubs/progress` sends `ProgressChanged` with one entry per stream (`useCases`, `graph`, `rights`): read
position, end, caught up
([modules, 5](https://github.com/gaeco-ekkodale/gaeco/blob/main/docs/developer/modules/05-ui-and-platform-conventions.md)).
Each reader adds its streams as an `IProgressSource` (`Platform/IProgressSource.cs`);
`ProgressBroadcastWorker` sends on change, at most every 500 ms, never on a timer. The hub is anonymous
for now: it carries no data.
