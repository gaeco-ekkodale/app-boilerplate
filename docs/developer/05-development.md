# Development

The steps from a fresh copy to a running app are in the [README](../../README.md#3-run-it-locally).

## Running locally

`start.bat` (repository root) runs `_docker/docker-compose.yml` with `docker-compose.override.yml`
(ports on localhost, http, builds from source) and creates a missing `_docker/.env` from
`.env.example`.

| Command | What it does |
|---|---|
| `start.bat 1 [channel]` | starts the app from images without a build, uploads the model |
| `start.bat 2` | builds the images from local source, starts the app, uploads the model |
| `start.bat 3` | builds the images from local source, starts nothing |
| `start.bat nobuild` | mode 1 with the tags in `_docker/.env` |
| `start.bat models` | only uploads the model |
| `start.bat demo` | runs the app's demo seed `_docker/demo/seed.py` once; the boilerplate has none and says so |

`start.bat demo` takes the stack's values from the `.env` of the gaeco repository and the helper
`gaeco_demo` from its `demodata/lib`: set `GAECO_EXT_DIR` to the gaeco repository (default `../gaeco`,
then `../gaeco-ext`).

The channel picks the images of mode 1: `1` latest-dev, `2` latest-test, `3` latest, `4` the tags in
`_docker/.env`. Channels 1–3 set every `*_TAG`, offer a pull and refuse `IMAGE_BASE_PATH=local`.
Missing arguments are asked for; modes 1 and 2 offer a clean start, which deletes the app's data (its
folders below `VOLUME_BASE_PATH`).

The model upload sends the files of `_docker/gaeco/` to the PlatformConfig Server
(`PLATFORMCONFIG_URL`, default `http://localhost:5134`), which stores them with the package
`app-boilerplate` as owner, as an install does. The package id comes from `manifest.yaml`. Demo data
goes into `_docker/demo/seed.py`
([modules, 1, "Demo data of an app"](https://github.com/gaeco-ekkodale/gaeco/blob/main/docs/developer/modules/01-setting-up-an-app.md)).

The client alone (`npm run dev`): [Frontend, standalone development](06-frontend.md#standalone-development).

## Tests

`Server/Api.Tests/` has one folder per part, like the server; they need no broker and no database.
Testing helpers of the projection packages (`*.Projection.Testing`) belong only in tests.

```bash
cd Server
dotnet test Gaeco.Boilerplate.sln
```

## Pack

```bash
_docker\pack.bat                                         # the ZIP, with gaeco/
```

The package check of the CI build applies the gaeco rules: one frontend per container, and every
file under `gaeco/` declared under `packageFiles`.

## Pipelines

`_pipeline/` and `build/` hold the CI build of every gaeco repo; they are not part of the public repository.
`_pipeline/` holds four pipelines, each only parameters for shared pipeline templates:

| File | Runs | Does |
|---|---|---|
| `pr.yml` | every PR to `dev` or `main` | names (naming.yaml), license headers, secrets, the package check, build, tests and Sonar of server and client |
| `integration.yml` | every commit on `dev` | images and package `X.Y.Z-dev.N`, `latest-dev` |
| `release.yml` | every commit on `main` | release candidate `X.Y.Z-rc.N`: images, package, git tag, `latest-test` |
| `deploy.yml` | by hand | `test`, or `prod`: `X.Y.Z` and `latest`, the package, the GitHub release `app-boilerplate` |

The jobs call the targets of `build/Build.cs`, a Nuke build on the shared package
`Gaeco.Pipelines.Build`: `ServerCI`, `ClientCI`, `PublishImages`, `Deploy`. The prod deploy publishes
the source tree to GitHub without the paths in `.githubignore`.
