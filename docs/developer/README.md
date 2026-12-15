# Building a gaeco app with the boilerplate

The boilerplate is the template for a complete gaeco app: a server that reads the graph of its use
cases and writes into its inbox, an App and a Viewer in the shell, and the app's model, packed for the
AppOrchestrator. These pages say how it follows the platform rules of the guide
[Building gaeco apps](https://github.com/gaeco-ekkodale/gaeco/blob/main/docs/developer/modules/README.md)
(*modules*); renaming, adapting the model and removing parts are in the [README](../../README.md).

## Pages

- [Architecture](01-architecture.md): how shell, App, Viewer and server fit together; the server's parts; memory
- [Interfaces](02-interfaces.md): assigned use cases, reading, rights, writing, links, progress
- [Data model](03-data-model.md): the model under `_docker/gaeco/` and the app's database
- [Configuration](04-configuration.md): identity and Kafka login, package labels, environment
- [Development](05-development.md): running locally, tests, pack, pipelines
- [Frontend](06-frontend.md): the plugin in the PluginHost: Module Federation, App and Viewer, props, token, routing, styling, notices, runtime configuration, standalone development
