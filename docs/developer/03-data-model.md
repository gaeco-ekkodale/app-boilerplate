# Data model

## The model

The app's model is under `_docker/gaeco/`: the classification `Note` with the properties `title`,
`text`, `author` and `created` (`boilerplate.guideline`) and the relation `isAbout` (a note on a node
of any class) (`boilerplate.ttl`). The notes live in the graph; the app's database holds what the
readers project, the replies (`reply`, the app's own data) and the sample requests. How to adapt it and
where its identifiers are used: [README, step 2](../../README.md#2-adapt-the-model).

## Database

- Your own PostgreSQL (`boilerplate-postgres`), bind mount under `${VOLUME_BASE_PATH}`.
- A change of the model: `dotnet ef migrations add <Name> --project Api --output-dir Data/Migrations`
  in `Server/` (`dotnet tool restore` once).
- Tables of the projection packages carry their prefix (`usecase_`, `graph_`, `access_`).
- Each part brings its tables in `AppDb.<Part>.cs` ([Architecture](01-architecture.md#the-server)); the
  tables of the two readers are compared in [Interfaces](02-interfaces.md#reading).
