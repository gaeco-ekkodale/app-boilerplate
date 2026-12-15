# Configuration

## Identity and Kafka login

- The app is one Keycloak client, `app-boilerplate`, for its Kafka login and as the audience of the
  user tokens. The server reads `KEYCLOAK_CLIENT_ID` and `KEYCLOAK_CLIENT_SECRET`
  (`Platform/KafkaSettings.cs`) and fails to start without them.
- Kafka: `Kafka__Address` (from the shared `KAFKA_ADDRESS`), SASL/OAUTHBEARER against
  `Kafka__TokenEndpoint` with scope `kafka`. `KafkaSettings.ApplyLogin` sets it on every client.
- Every name follows from the client: consumer groups and transactional ids `app-boilerplate.<purpose>`
  (`KafkaSettings.Id`), the inbox `GraphTopics.Inbox(clientId)`, the message key and `ce_source`.
- User tokens: JWT bearer with the audience `app-boilerplate`; the client roles of
  `resource_access.app-boilerplate.roles` become role claims (`Platform/ClientRoles.cs`); writing
  requires the role `editor` (label `app.client.role.editor`).
- Logging: Kafka logs its connection state (lost, back), not each message
  (`Platform/KafkaConnectionLog.cs`).

## The package

What the AppOrchestrator installs: `_docker/` with `manifest.yaml`, `docker-compose.yml`,
`.env.schema.yaml`, the icon, the README for the store, and the model under `gaeco/`. The format is in the
[modules guide](https://github.com/gaeco-ekkodale/gaeco/blob/main/docs/developer/modules/01-setting-up-an-app.md).

## Labels

The platform reads everything it needs from the labels of the running containers.

| Label | On | What |
|---|---|---|
| `app.client: "app-boilerplate"` | every service | The app's identity: one Keycloak client for server, App and Viewer. The PlatformConfig Server creates it. |
| `app.client.secret` | the server | The client secret, from the generated schema field `KEYCLOAK_CLIENT_SECRET`; makes the client confidential. A frontend-only app leaves it out. |
| `app.client.kafka=true` | the server | Kafka rights: read the platform topics, its own groups and transactional ids `app-boilerplate.*`. |
| `app.client.inbox=true` | the server | The inbox `ekkodale.gaeco.graph.inbox.app-boilerplate` and the right to write it. A pure consumer leaves it out. |
| `app.client.role.<role>` | the server | A client role, e.g. `editor`, which the server requires to write; the value is its description. `user` exists always. |
| `app.client.audiences` | the clients | Other clients the plugin's token must name, to call their servers. |
| `app.mfe.*` | the clients | App or Viewer: [Frontend](06-frontend.md#app-and-viewer-labels). |

## Environment

`.env.schema.yaml` describes every variable the compose file uses; the AppOrchestrator asks for them,
fills the shared ones and generates `secret: true, generate: true` fields.

| Variable | Used by | What |
|---|---|---|
| `KAFKA_ADDRESS`, `KEYCLOAK_URL`, `KEYCLOAK_REALM`, `KEYCLOAK_SERVER_HOSTNAME` | server | The platform: the broker and Keycloak inside the Docker network, the issuer of the user tokens. |
| `KEYCLOAK_CLIENT_SECRET` | server, label | Generated. |
| `BOILERPLATE_SERVER_HOSTNAME` | server, clients | The server's host name behind Traefik; the clients call it. |
| `MOUNT_ROUTE` | App | The route in the shell. |
| `BOILERPLATE_POSTGRES_*` | server, database | The app's own database. |
| `IMAGE_BASE_PATH`, `BOILERPLATE_*_TAG` | all | The images; the release pipeline writes the tags. |
| `STACK_NAME`, `ENVIRONMENT_NETWORK`, `TRAEFIK_NETWORK`, `VOLUME_BASE_PATH` | all | Set by the AppOrchestrator. Bind mounts start with `${VOLUME_BASE_PATH}`. |

`.env.schema.local.yaml` describes the local variant (with the override and its `*_OUTERPORT`
variables). The dev secrets in `.env.example` and `Server/Api/appsettings.Development.json` are for
the local stack only. The client's variables at run time: [Frontend](06-frontend.md#runtime-configuration).
