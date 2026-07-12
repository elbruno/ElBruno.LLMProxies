# Architecture

## Components

- **OllamaProxy** (`src/proxies/OllamaProxy`, port **5099**)
- **FoundryProxy** (`src/proxies/FoundryProxy`, port **5100**)
- **FoundryLocalProxy** (`src/proxies/FoundryLocalProxy`, port **5101**)
- **Analytics.Api** (`src/analytics/Analytics.Api`, port **5110**)
- **Analytics.Web** (`src/analytics/Analytics.Web`, port **5103**)
- **ProxiesTestApp** (`src/proxies/ProxiesTestApp`)
- **AppHost** (`src/AppHost`)
- **OpenTelemetry Collector** (`infra/otel-collector/collector-config.v1.yaml`, image `otel/opentelemetry-collector-contrib:0.105.0`, full mode only)

## Aspire telemetry modes

- **`lite` (default):** AppHost orchestrates application resources without the collector container. This mode does not require Docker/Podman and sends usage traces directly from proxies to `Analytics.Api`.
- **`full`:** AppHost also orchestrates `otel-collector` for fan-out telemetry to both Aspire Dashboard and `Analytics.Api`.

## Usage analytics flow

1. Proxies emit `gen_ai.*` spans through OTLP HTTP/protobuf (`OTEL_EXPORTER_OTLP_PROTOCOL=http/protobuf`).
2. In `lite` mode:
   - Aspire-provided OTLP settings continue exporting telemetry to the Aspire Dashboard.
   - AppHost injects `ANALYTICS_OTLP_HTTP_ENDPOINT` into each proxy.
   - Proxies add a traces-only OTLP HTTP/protobuf exporter to `Analytics.Api` (`/v1/traces`) so usage ingestion works without a collector.
3. In `full` mode, proxies export once to Collector and collector fans out downstream.
4. Collector receives telemetry on:
   - `4317` OTLP gRPC
   - `4318` OTLP HTTP/protobuf
5. In `full` mode, Collector trace pipeline fans out to:
   - Aspire Dashboard OTLP gRPC. AppHost's `WithOtlpExporter(OtlpProtocol.Grpc)` injects the runtime-assigned, container-reachable dashboard endpoint and the dashboard API key.
   - `Analytics.Api` OTLP HTTP receiver. AppHost injects the `analytics-api` endpoint reference into `ANALYTICS_OTLP_HTTP_ENDPOINT`, so container/host addressing is resolved by Aspire.
6. `Analytics.Api` ingests `/v1/traces` OTLP payloads, maps completed client/server GenAI spans into usage events, deduplicates by `traceId + spanId`, and stores in SQLite.
7. `Analytics.Web` queries `Analytics.Api` under `/usage/*` for summaries and pricing cards.
8. Cost estimation remains cloud-only; local providers (Ollama/Foundry Local) stay token-only.

## Analytics.Api OTLP ingestion behavior

- Endpoint: `POST /v1/traces` (`application/x-protobuf`).
- Accepted spans: completed client/server spans containing GenAI metadata (`gen_ai.*` or `llm.proxy`).
- Mapping:
  - provider: `gen_ai.system` (fallback from proxy name)
  - proxy: `llm.proxy` (fallback `service.name`)
  - model: `gen_ai.request.model` (fallback `gen_ai.response.model`)
  - token usage: `gen_ai.usage.input_tokens`, `gen_ai.usage.output_tokens`, `gen_ai.usage.total_tokens`
  - idempotency key: `otlp:{traceId}:{spanId}`
- Duplicate spans are idempotent and do not double count.
- Missing usage spans are ignored; malformed spans are rejected with OTLP partial-success details.
- ASP.NET Core tracing excludes `/v1/traces`, so the ingestion request's server span is not exported back through the Collector.
- Proxies also emit the `gen_ai.client.token.usage` histogram with input/output token-type attributes.

## Persistence

`AnalyticsDbContext` is standalone and only contains:

- `UsageTelemetryEvents`
- `UsagePricingCards`

The API applies checked-in EF Core migrations at startup with `Database.MigrateAsync()`.

No `ElBruno.CopilotHarness.*` assemblies are referenced.

## Azure pricing refresh

- The Azure Retail Prices query targets `serviceName eq 'Foundry Models'` consumption meters.
- Token units (`1K`, `1M`, and related units) are normalized to USD per one million tokens.
- Standard input/output meters are paired by canonical proxy model ID and effective date; global rates are preferred over data-zone and regional duplicates.
- Batch, cached, fine-tuned, hosting, media, and other non-standard chat meters are excluded.
- Manual override cards are stored separately and retain estimator precedence over refreshed cards.

## Collector decoupling and limits (full mode)

- Collector uses the standard `batch` processor plus exporter retry/sending queue.
- Proxy request paths remain non-blocking and never call analytics endpoints directly.
- Current queueing is in-memory only (no persistent disk queue configured): telemetry can be dropped if collector process restarts or memory pressure forces evictions.
