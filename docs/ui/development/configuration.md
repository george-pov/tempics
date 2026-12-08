# Runtime Configuration

The browser needs valid public configuration to start. Keep credentials, tokens,
and connection strings out of it.

## Contract

Start from the [example configuration](../../../src/ui/config.example.json).
The [schema](../../../src/ui/src/app/shared/config/config.schema.json) and
[validator](../../../src/ui/src/app/shared/config/validate-config.ts) define
accepted values. Use [Entra setup](../../operations/entra-setup.md) to obtain
registration values.

## Setup And Recovery

[Local setup](../../getting-started.md) uses an ignored configuration file.
[Deployment](../../operations/deployment.md) supplies it per environment.

If the app fails to start, check that the intended host serves the file as JSON
without a redirect. Correct the values or hosting response and reload.
See the [hosting guide](../../operations/ui-storage.md).
