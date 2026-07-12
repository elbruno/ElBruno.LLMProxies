# RunBook

## Prerequisites

- .NET SDK **10.0.301** (see `global.json`)
- Aspire-compatible environment for `src/AppHost`
- Docker or Podman (**only** for full telemetry mode with collector container)
- Optional:
  - Ollama for `OllamaProxy`
  - Azure Foundry credentials for `FoundryProxy`
  - Foundry Local runtime for `FoundryLocalProxy`

## Default ports

- OllamaProxy: `http://localhost:5099`
- FoundryProxy: `http://localhost:5100`
- FoundryLocalProxy: `http://localhost:5101`
- Analytics.Api: `http://localhost:5110`
- Analytics.Web: `http://localhost:5103`
- Aspire Dashboard UI and OTLP receiver: assigned by Aspire at runtime (including isolated runs)
- OTel Collector container receiver ports (full mode):
  - OTLP gRPC `4317` (container target)
  - OTLP HTTP/protobuf `4318` (container target)

## Build and test

```powershell
dotnet restore .\ElBruno.LLMProxies.slnx
dotnet build .\ElBruno.LLMProxies.slnx -c Debug
dotnet test .\ElBruno.LLMProxies.slnx -c Debug
```

## Run entire stack (Aspire)

`lite` mode (default, no container runtime required). Proxies export traces to Aspire Dashboard and directly to `Analytics.Api` OTLP ingestion:

```powershell
aspire start --apphost .\src\AppHost\AppHost.csproj --non-interactive
```

`full` mode (collector enabled, Docker/Podman required):

```powershell
$env:Parameters__TelemetryMode='full'
aspire start --apphost .\src\AppHost\AppHost.csproj --non-interactive
```

Collector runtime config (full mode) is mounted from:

- `infra\otel-collector\collector-config.v1.yaml`

## Run analytics standalone

```powershell
cd .\src\analytics\Analytics.Api
dotnet run

cd ..\Analytics.Web
dotnet run
```

`Analytics.Api` stores data at `App_Data\usage-telemetry.db` and enforces a default raw retention window of **90 days**.

## Verify collector fan-out end-to-end (full mode)

1. Start AppHost in full mode (`$env:Parameters__TelemetryMode='full'`) with `aspire start --apphost .\src\AppHost\AppHost.csproj --non-interactive`.
2. Send one or more chat requests through any proxy (`5099`, `5100`, `5101`).
3. Verify traces in Aspire Dashboard:
   - Open Traces view and confirm GenAI spans include `gen_ai.usage.*`.
4. Verify analytics ingestion:
   - `GET http://localhost:5110/usage/summary?fromUtc=<iso>&toUtc=<iso>`
   - Confirm event count/tokens increase.

## Verify no-Docker usage analytics (lite mode)

1. Start AppHost in lite mode:
   - `aspire start --apphost .\src\AppHost\AppHost.csproj --non-interactive`
2. Send one or more chat requests through any proxy (`5099`, `5100`, `5101`).
3. Verify traces in Aspire Dashboard:
   - Open Traces view and confirm GenAI spans include `gen_ai.usage.*`.
4. Verify analytics ingestion:
   - `GET http://localhost:5110/usage/summary?fromUtc=<iso>&toUtc=<iso>`
   - Confirm event count/tokens increase without an `otel-collector` resource.

## OTLP endpoints and protocols

- In lite mode, proxies keep Aspire OTLP export behavior and additionally export traces directly to `ANALYTICS_OTLP_HTTP_ENDPOINT` (`/v1/traces`) using OTLP HTTP/protobuf.
- In full mode, proxies and Analytics.Api export telemetry to Collector using `OTEL_EXPORTER_OTLP_PROTOCOL=http/protobuf`.
- In full mode, Collector exports to Aspire Dashboard using the runtime endpoint and API key injected by AppHost's `WithOtlpExporter`.
- In full mode, Collector exports traces to the Aspire-resolved Analytics.Api endpoint using OTLP HTTP/protobuf (`otlphttp` exporter to `/v1/traces`).
- Analytics.Api excludes `/v1/traces` from ASP.NET Core tracing to prevent an ingestion feedback loop.

## Troubleshooting

- **No traces in Dashboard + no analytics events**
  - Check `otel-collector` resource is running in Aspire and config mount path exists.
- **Traces visible in Dashboard but not in Analytics.Api (lite mode)**
  - Confirm proxies received `ANALYTICS_OTLP_HTTP_ENDPOINT` in Aspire resource environment.
  - Confirm `Analytics.Api` is running and `POST /v1/traces` receives `application/x-protobuf`.
- **Traces visible in Dashboard but not in Analytics.Api**
  - Inspect the `otel-collector` environment in Aspire and confirm `ANALYTICS_OTLP_HTTP_ENDPOINT` resolves to the `analytics-api` resource.
  - Check `POST /v1/traces` receives `application/x-protobuf`.
- **Collector cannot export to the Dashboard**
  - Confirm AppHost injected `OTEL_EXPORTER_OTLP_ENDPOINT` and `ASPIRE_DASHBOARD_OTLP_API_KEY` into `otel-collector`.
  - Do not replace these values with a fixed dashboard port; Aspire assigns the endpoint for the current run.
- **Analytics.Api returns OTLP partial success**
  - `rejected>0`: malformed GenAI spans were rejected.
  - `ignored>0`: spans missing usage attributes were intentionally ignored.
- **Collector buffering expectations**
  - Batch processor + sending queue decouple proxy request latency from downstream availability.
  - Queue is in-memory only (no durable queue configured): collector restarts can lose buffered telemetry.

## Security note

Current local-development defaults are localhost-oriented and unauthenticated for `Analytics.Api`. API authentication/authorization hardening is intentionally deferred to a later phase.
