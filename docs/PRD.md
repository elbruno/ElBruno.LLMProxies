# ElBruno.LLMProxies — Product Requirements Document

**Version:** 1.1  
**Date:** 2026-07-12  
**Author:** Morpheus, Lead Architect (generated for Bruno Capuano)  
**Status:** Draft — Architecture decisions confirmed 2026-07-11; corrected per Bruno Capuano review

---

## Table of Contents

1. [Vision and Problem Statement](#1-vision-and-problem-statement)
2. [Goals and Non-Goals](#2-goals-and-non-goals)
3. [Personas and Use Cases](#3-personas-and-use-cases)
4. [Target Repository Layout](#4-target-repository-layout)
5. [Architecture and Runtime Data Flow](#5-architecture-and-runtime-data-flow)
6. [Functional Requirements](#6-functional-requirements)
7. [Security and Privacy Requirements](#7-security-and-privacy-requirements)
8. [Quality Attributes and Engineering Conventions](#8-quality-attributes-and-engineering-conventions)
9. [Migration Scope from ElBruno.CopilotHarness](#9-migration-scope-from-elbrunocopilotharness)
10. [Phased Delivery Plan](#10-phased-delivery-plan)
11. [Acceptance Criteria and Definition of Done](#11-acceptance-criteria-and-definition-of-done)
12. [Open Decisions and Risks](#12-open-decisions-and-risks)
13. [Squad Initialization Context](#13-squad-initialization-context)

---

## 1. Vision and Problem Statement

### Vision

**ElBruno.LLMProxies** is a self-contained, independently buildable .NET 10 library of OpenAI-compatible proxy services that lets developers route VS Code GitHub Copilot BYOK (Bring Your Own Key / Model) traffic through their own local or cloud LLM endpoints, while capturing token usage telemetry and providing a lightweight cost-estimation analytics dashboard — all without depending on the broader ElBruno.CopilotHarness routing platform.

### Problem Statement

The three proxy services (OllamaProxy, FoundryProxy, FoundryLocalProxy), their shared libraries (Proxies.Common, Proxies.ServiceDefaults), the test application (ProxiesTestApp), and the analytics website (Analytics.Web) currently live inside **ElBruno.CopilotHarness** — a larger BYOK routing platform. The analytics persistence and HTTP API are tightly coupled to `Router.Api` and `Router.Core`, meaning:

- The three proxy services (OllamaProxy, FoundryProxy, FoundryLocalProxy) each run standalone with `dotnet run`, but they cannot be demonstrated or contributed to in isolation because their repository context is intertwined with unrelated harness services.
- Analytics.Web calls `Router.Api`'s admin endpoints at a fixed harness port (5117), making it completely non-functional outside the harness AppHost. The proxy READMEs are misleading only in their analytics/dashboard section — the proxies themselves already run standalone.
- Contributors who only care about proxy samples or analytics are blocked by unrelated harness setup (model routing rules, admin wizard, MAF agents, etc.).
- There is no dedicated repository for the proxy components; they cannot be packaged, documented, or released independently.

This repository extracts, decouples, and completes these components into a standalone product.

---

## 2. Goals and Non-Goals

### Goals

- **G1.** Provide three production-quality OpenAI-compatible proxy services (OllamaProxy, FoundryProxy, FoundryLocalProxy) that work standalone with `dotnet run` or as an orchestrated group via the Aspire AppHost.
- **G2.** Extract the analytics persistence boundary (ingest, query, pricing, cost estimation) out of Router.Api/Router.Core into a standalone `Analytics.Api` project with its own SQLite database.
- **G3.** Update `Analytics.Web` to target `Analytics.Api` rather than the harness Router.Api, making it fully functional without ElBruno.CopilotHarness.
- **G4.** Preserve and extend the OpenTelemetry GenAI semantic-convention instrumentation already present in the proxies (gen_ai.* span attributes, token usage histograms, LlmActivity source).
- **G5.** Wire the Aspire AppHost so all six application resources (3 proxies + ProxiesTestApp + Analytics.Api + Analytics.Web) are always orchestrated together, with optional OTel Collector fan-out in `full` telemetry mode to feed both the Aspire Dashboard and Analytics.Api.
- **G6.** Maintain full unit-test and integration-test coverage for all migrated and new code.
- **G7.** Ensure the repository is independently buildable and testable with no references to ElBruno.CopilotHarness.

### Non-Goals

- **NG1.** This repository is NOT a model router. No routing rules engine, no MAF agents, no Admin.Web wizard.
- **NG2.** No authentication or multi-tenant access control in Phase 1. API key support is an open decision (see §12).
- **NG3.** No PostgreSQL or Redis. SQLite is the only persistence engine in scope.
- **NG4.** No VS Code extension. No Judge. No continuous evaluation. No AI Judge.
- **NG5.** During all development phases, this repository must not modify `ElBruno.CopilotHarness`; the harness continues to run independently. In the **final extraction cleanup phase** (after all components are fully migrated and validated), `ElBruno.CopilotHarness` will remove the migrated proxy files and cross-link the new repository. Until that cleanup phase, the source repository is strictly read-only.
- **NG6.** Analytics cost estimates are planning tools, not billing artifacts.

---

## 3. Personas and Use Cases

### P1 — Developer Demo Author
Bruno or any presenter who wants to demo VS Code Copilot BYOK on stage with three proxy types running simultaneously.  
**Use case:** `dotnet run` from any proxy folder, or `dotnet run` from `src/proxies/AppHost` to start all three at once and open the Aspire dashboard.

### P2 — Local AI Experimenter
A developer running local Ollama models or Microsoft Foundry Local offline, who wants to see token usage without subscribing to any cloud service.  
**Use case:** Point VS Code Copilot at OllamaProxy or FoundryLocalProxy and open Analytics.Web to see token counts and estimated local cost (token-only, no $USD).

### P3 — Azure OpenAI User
A developer with an Azure OpenAI / Microsoft Foundry deployment who wants to track token spend without exporting to Azure Monitor.  
**Use case:** Configure FoundryProxy with secrets, run the AppHost, open Analytics.Web to see USD-estimate cards refreshed from the Azure Retail Prices API.

### P4 — OSS Contributor
A developer who wants to add a new proxy type (e.g. AnthropicProxy, GeminiProxy) or improve the analytics UI.  
**Use case:** Clone the repo, run `dotnet build`, add a new project under `src/proxies/`, register it in AppHost, write tests, submit a PR.

### P5 — Harness Integrator (secondary)
A developer running ElBruno.CopilotHarness who wants to see analytics for proxies alongside harness traffic.  
**Use case:** Point the harness AppHost's `TelemetryApiBaseUrl` parameter at a running Analytics.Api from this repo. This use case must work but is not the primary integration test target.

---

## 4. Target Repository Layout

```
ElBruno.LLMProxies/
├── README.md
├── LICENSE
├── global.json                         # pinned .NET SDK version
├── Directory.Build.props               # shared MSBuild properties
├── Directory.Packages.props            # centralized NuGet versions (CPM)
├── ElBruno.LLMProxies.slnx            # solution file (all projects)
├── docs/
│   └── PRD.md                          # this file
├── src/
│   ├── proxies/
│   │   ├── Proxies.Common/             # shared: CopilotMessageExtractor, GenAiUsageTelemetry
│   │   ├── Proxies.ServiceDefaults/    # shared: AddProxiesServiceDefaults(), LlmActivity
│   │   ├── OllamaProxy/               # port 5099 — Ollama pass-through proxy
│   │   ├── FoundryProxy/              # port 5100 — Azure OpenAI / Foundry cloud proxy
│   │   ├── FoundryLocalProxy/         # port 5101 — Microsoft Foundry Local (phi-4-mini) proxy
│   │   └── ProxiesTestApp/            # Blazor Server: health/chat/compare UI
│   ├── analytics/
│   │   ├── Analytics.Api/             # new: HTTP API for usage ingest, query, pricing
│   │   └── Analytics.Web/             # moved: Blazor Server dashboard (targets Analytics.Api)
│   └── AppHost/                       # Aspire orchestrator for ALL services
└── tests/
    ├── Proxies.Common.Tests/           # unit tests: CopilotMessageExtractor, GenAiUsageTelemetry
    ├── Analytics.Api.Tests/            # unit + integration tests for Analytics.Api
    └── Analytics.Web.Tests/            # component/integration tests for Analytics.Web
```

**Rules:**
- Only `README.md`, `LICENSE`, `global.json`, `Directory.Build.props`, `Directory.Packages.props`, and the solution file live at the repository root.
- All documentation lives under `docs/`.
- All production code lives under `src/`.
- All tests live under `tests/`.
- No project may reference `ElBruno.CopilotHarness.*` assemblies.

---

## 5. Architecture and Runtime Data Flow

### 5.1 Component Map

```
┌─────────────────────────────────────────────────────────────────────────┐
│  VS Code Copilot (BYOK client)                                          │
└──────┬──────────────┬──────────────────┬──────────────────────────────-─┘
       │ :5099        │ :5100            │ :5101
       ▼              ▼                  ▼
  OllamaProxy    FoundryProxy    FoundryLocalProxy
       │              │                  │
       │   (HTTP upstream)               │
       ▼              ▼                  ▼
    Ollama     Azure OpenAI /       Foundry Local
  :11434       Foundry cloud         SDK (phi-4-mini)
       │              │                  │
       └──────────────┴──────────────────┘
                      │
              OTLP (single export per proxy)
          (gen_ai.* attributes,
           token usage histograms)
                      │
         ┌────────────▼────────────────┐
         │     OTel Collector          │  (infrastructure resource in AppHost)
         │   fan-out to two sinks      │
         └────────┬───────────┬────────┘
                  │           │
       OTLP       │           │  OTLP / HTTP exporter
                  ▼           ▼
     ┌────────────────┐   ┌────────────────────────┐
     │ Aspire Dashboard│   │     Analytics.Api       │  :5110 (see §12 — port TBD)
     │ localhost:18888 │   │  OTLP-compatible        │
     │ traces·metrics  │   │  ingestion endpoint     │
     │ structured logs │   │  GET /usage/summary     │
     └────────────────┘   │  GET /usage/pricing/*   │
                          └──────────┬──────────────┘
                                     │ EF Core / SQLite
                                     ▼
                             usage-telemetry.db
                          ┌──────────▲──────────────┐
                          │  Analytics.Web :5103    │  Blazor Server dashboard
                          └─────────────────────────┘
```

The OTel Collector is the **required fan-out mechanism in `full` telemetry mode**. Each proxy emits OTLP **once** to the Collector; the Collector forwards to both the Aspire Dashboard and Analytics.Api. Proxies have **no direct HTTP dependency on Analytics.Api**. Latency isolation is provided by the OTel SDK's built-in asynchronous batch exporter — no hand-written fire-and-forget HTTP calls are used. In `lite` mode (default), AppHost still orchestrates all application resources without requiring a container runtime.

### 5.2 Proxy Request Lifecycle (per proxy, identical pattern)

```
VS Code  →  [Proxy :port]
               │
               ├─ 1. Parse request body as JsonObject
               ├─ 2. Extract user message via CopilotMessageExtractor  (log only)
               ├─ 3. Inject stream_options.include_usage = true
               ├─ 4. Start LlmActivity span (gen_ai.* attributes)
               ├─ 5. Forward to upstream (streaming or non-streaming)
               ├─ 6. Stream or buffer response back to VS Code
               ├─ 7. Extract token usage via GenAiUsageTelemetry
               ├─ 8. SetResult on LlmActivity span (tokens, latency, model)
               └─ 9. OTLP SDK batch-exports closed span to OTel Collector
                     (asynchronous, non-blocking — proxy latency is unaffected
                      by analytics availability; no hand-written HTTP calls)
```

### 5.3 Analytics.Api Responsibilities

- Accept telemetry from the OTel Collector via an OTLP-compatible ingestion endpoint; extract `gen_ai.*` span attributes and token usage metrics from the OTLP payload.
- Store usage records in SQLite via EF Core (`UsageTelemetryEntity`).
- Apply configurable retention policy on ingest.
- Serve `GET /usage/summary` aggregated by proxy / provider / model, with date range filter.
- Serve `GET /usage/pricing/cards` from `UsagePricingCatalogEntity` (SQLite).
- `POST /usage/pricing/refresh/azure-retail` — fetch Azure Retail Prices API and upsert pricing cards. **Automatic weekly refresh** is scheduled on a background `IHostedService`; manual trigger via this endpoint is also available. Audited manual overrides (provider, model, price, updatedBy, reason) are preserved across automatic refreshes.
- `POST /usage/pricing/cards/override` — manual pricing override.
- Expose `/health` endpoint.
- Emit OTel traces and metrics via `Proxies.ServiceDefaults` (or its own ServiceDefaults).

### 5.4 Analytics.Web Responsibilities

- Blazor Server dashboard (Aspire-enabled, targeting Analytics.Api via `TelemetryApi:BaseUrl` config).
- Display token usage summary table (proxy × provider × model × time window).
- Display estimated USD cost per row (from pricing cards; "planning only" disclaimer).
- Display pricing catalog cards.
- Trigger Azure Retail Prices refresh via button.
- Health endpoint at `/health/analytics`.

### 5.5 AppHost Orchestration

All six application resources are registered in a single Aspire AppHost. The OTel Collector infrastructure resource is registered when telemetry mode is `full`.

| Resource name         | Project / Type              | Fixed Port |
|-----------------------|-----------------------------|------------|
| `ollama-proxy`        | OllamaProxy (app)           | 5099       |
| `foundry-proxy`       | FoundryProxy (app)          | 5100       |
| `foundry-local-proxy` | FoundryLocalProxy (app)     | 5101       |
| `proxies-test-app`    | ProxiesTestApp (app)        | (dynamic)  |
| `analytics-api`       | Analytics.Api (app)         | TBD §12    |
| `analytics-web`       | Analytics.Web (app)         | 5103       |
| `otel-collector`      | OTel Collector (infra)      | 4317/4318  |
| *(Aspire Dashboard)*  | *(built-in)*                | 18888      |

`analytics-web` waits for `analytics-api`. In `full` mode, the OTel Collector is configured with:
- **Receiver:** OTLP (from all three proxies and Analytics.Api)
- **Exporters:** Aspire Dashboard OTLP endpoint + Analytics.Api ingestion endpoint

In `full` mode, proxies receive the OTel Collector OTLP endpoint via `OTEL_EXPORTER_OTLP_ENDPOINT` (Aspire injects this automatically). Proxies do **not** receive `AnalyticsApi__BaseUrl` — they have no direct HTTP dependency on Analytics.Api.

---

## 6. Functional Requirements

### 6.1 OllamaProxy (migrated, port 5099)

| ID    | Requirement |
|-------|-------------|
| OP-01 | `GET /v1/models` — returns installed Ollama models discovered from `GET {ollamaBaseUrl}/api/tags` plus the utility model alias. |
| OP-02 | `POST /v1/chat/completions` — streaming and non-streaming; forwards to `{ollamaBaseUrl}/api/chat` after rewriting to Ollama wire format. |
| OP-03 | Rewrites utility model alias (`copilot-utility-small` or configured value) to the default/first installed model. |
| OP-04 | Logs the user-typed ask extracted by `CopilotMessageExtractor` at Information level (`[copilot ask]`). |
| OP-05 | `GET /health` — JSON status including configured Ollama URL and reachability. |
| OP-06 | OTel span closed after each completion; token usage attributes are batch-exported to the OTel Collector by the OTLP SDK. No direct HTTP call to Analytics.Api from this proxy. |
| OP-07 | OTel span: `gen_ai.system=ollama`, `gen_ai.operation.name=chat`, token tags on completion. |

### 6.2 FoundryProxy (migrated, port 5100)

| ID    | Requirement |
|-------|-------------|
| FP-01 | `GET /v1/models` — returns configured deployment allowlist plus utility model alias. |
| FP-02 | `POST /v1/chat/completions` — streaming and non-streaming; proxies to Azure OpenAI REST API (`{resourceBase}/openai/deployments/{deployment}/chat/completions?api-version={version}`). |
| FP-03 | Deployment pass-through: if the requested model id is in the allowlist, use it as the deployment name. Otherwise fall back to configured default deployment. |
| FP-04 | Strips `temperature` and `top_p` from requests when `Foundry:StripUnsupportedSamplingParams=true` (default). |
| FP-05 | Reads secrets (`Foundry:Endpoint`, `Foundry:ApiKey`, `Foundry:Deployment`) from .NET User Secrets; never from appsettings.json. |
| FP-06 | `GET /health` — JSON status including target host (redacted key). |
| FP-07 | OTel span closed after each completion; token usage attributes are batch-exported to the OTel Collector by the OTLP SDK. No direct HTTP call to Analytics.Api from this proxy. |
| FP-08 | OTel span: `gen_ai.system=azure_openai`, token tags on completion. |

### 6.3 FoundryLocalProxy (migrated, port 5101)

| ID    | Requirement |
|-------|-------------|
| FL-01 | At startup, initialize the Foundry Local C# SDK (`Microsoft.AI.Foundry.Local`), download phi-4-mini if not cached, load the model, discover the SDK's internal REST base URL. |
| FL-02 | `GET /v1/models` — returns loaded models (default + additional) plus utility model alias. |
| FL-03 | `POST /v1/chat/completions` — streaming and non-streaming; proxies to the SDK's internal OpenAI-compatible REST server. |
| FL-04 | Supports additional models via `FoundryLocal:AdditionalModels` configuration. |
| FL-05 | `GET /health` — JSON status including SDK daemon state and loaded models. |
| FL-06 | OTel span closed after each completion; token usage attributes are batch-exported to the OTel Collector by the OTLP SDK. No direct HTTP call to Analytics.Api from this proxy. |
| FL-07 | OTel span: `gen_ai.system=foundry_local`, token tags on completion (note: local providers may return zero token counts — token-only, no USD cost estimate). |
| FL-08 | Fully offline after first download. No Azure credentials required. |

### 6.4 Proxies.Common (migrated, shared library)

| ID    | Requirement |
|-------|-------------|
| PC-01 | `GenAiUsageTelemetry.EnsureStreamUsageRequested(JsonObject)` — injects `stream_options.include_usage=true` for streaming requests. |
| PC-02 | `GenAiUsageTelemetry.ExtractStreamingUsage(string)` — parses token usage from SSE body (scans backwards for last `data:` line with `"usage"`). |
| PC-03 | `GenAiUsageTelemetry.ExtractNonStreamingUsage(string)` — parses token usage from non-streaming JSON body. |
| PC-04 | `CopilotMessageExtractor.GetLastUserMessageText(JsonObject)` — extracts the user-typed text from a Copilot Chat-wrapped request, stripping XML envelope tags. |
| PC-05 | `GenAiUsageRecord` record: `InputTokens`, `OutputTokens`, `TotalTokens`, `ResponseModel` (all nullable). |

### 6.5 Proxies.ServiceDefaults (migrated, shared library)

| ID    | Requirement |
|-------|-------------|
| SD-01 | `AddProxiesServiceDefaults()` extension — wires OpenTelemetry traces, metrics, logs; registers health-check service. |
| SD-02 | OTel traces: ASP.NET Core instrumentation + HttpClient instrumentation + `LlmActivity` source + application assembly source. |
| SD-03 | OTel metrics: ASP.NET Core + HttpClient + .NET Runtime instrumentation. |
| SD-04 | OTLP export only when `OTEL_EXPORTER_OTLP_ENDPOINT` is present (Aspire injects this). Standalone `dotnet run` emits nothing to OTLP. |
| SD-05 | `LlmActivity.StartChat(proxy, model, streaming)` — creates a GenAI client span following OTel GenAI semantic conventions. |
| SD-06 | `LlmActivity.SetResult(activity, latencyMs, inputTokens, outputTokens, totalTokens, responseModel, error)` — records result tags on the span. |
| SD-07 | `LlmActivity.SourceName = "Proxies.LlmActivity"` — registered with the tracer provider. |

### 6.6 ProxiesTestApp (migrated, Blazor Server)

| ID    | Requirement |
|-------|-------------|
| TA-01 | `/` — Health dashboard: polls `/health` for each proxy every N seconds; shows status badges. |
| TA-02 | `/chat` — Interactive streaming chat: proxy selector, model selector, system prompt, chat history, token count display. |
| TA-03 | `/compare` — Side-by-side comparison: same prompt sent to all three proxies simultaneously, renders three response streams. |
| TA-04 | `RequestHistoryService` (singleton) — stores request history across Blazor connections. |
| TA-05 | Proxy URLs injectable via `ProxyUrls:{Ollama,Foundry,FoundryLocal}` configuration (Aspire sets these; `appsettings.json` provides standalone defaults). |

### 6.7 Analytics.Api (new, extracted)

| ID    | Requirement |
|-------|-------------|
| AA-01 | OTLP-compatible ingestion: accepts OTLP span exports from the OTel Collector (via `POST /v1/traces` or a collector HTTP exporter endpoint); extracts `gen_ai.*` span attributes and token usage to create `UsageTelemetryEntity` records. Idempotency key deduplication prevents duplicate records from collector retries. |
| AA-02 | `GET /usage/summary?fromUtc=&toUtc=&proxy=&provider=&model=` — returns aggregated token counts + USD estimate per (proxy, provider, model) row. |
| AA-03 | `GET /usage/events?fromUtc=&toUtc=&proxy=&provider=&model=` — returns raw event list (for client-side charting). |
| AA-04 | `GET /usage/pricing/cards?provider=&model=` — returns pricing catalog entries. |
| AA-05 | `POST /usage/pricing/cards/override` — manual pricing override (provider, model, operation, input$/1M, output$/1M, effective dates, updatedBy, reason). |
| AA-06 | `POST /usage/pricing/refresh/azure-retail` — triggers an immediate live fetch from `https://prices.azure.com/api/retail/prices` and upserts pricing cards. A background `IHostedService` also runs this fetch **automatically every 7 days**. Audited manual overrides (set via AA-05) are preserved across automatic refreshes and never overwritten by the automated fetch. |
| AA-07 | `POST /usage/retention/run` — applies configured retention policy on demand; returns deleted row count. |
| AA-08 | Retention is configurable (`Analytics:Retention:Enabled`, `Analytics:Retention:MaxAgeDays`). Automatic retention applied on each ingest (AA-01). |
| AA-09 | SQLite via EF Core; `UsageTelemetryEntity` and `UsagePricingCardEntity` tables; EF Core migrations checked in. |
| AA-10 | `GET /health` — standard health endpoint. |
| AA-11 | OTel instrumentation via `Proxies.ServiceDefaults` (or equivalent). |
| AA-12 | USD cost estimate disclaimer field: `"Estimated USD is for planning only and is not billed cost. Unknown rates remain token-only."` |
| AA-13 | No prompt text is accepted or persisted. Only token counts, model names, timestamps, and proxy/provider identifiers are stored. |

### 6.8 Analytics.Web (moved and updated, Blazor Server)

| ID    | Requirement |
|-------|-------------|
| AW-01 | Targets `Analytics.Api` via `TelemetryApi:BaseUrl` configuration (default: `http://localhost:{analyticsApiPort}`). |
| AW-02 | Usage summary page: date range picker, table with proxy / provider / model / input tokens / output tokens / total tokens / estimated USD. |
| AW-03 | Per-row tooltip: "Estimate unavailable" with reason when no pricing card exists. |
| AW-04 | Pricing catalog page: lists all cards, grouped by provider/model. |
| AW-05 | "Refresh Azure Retail Prices" button — calls `POST /usage/pricing/refresh/azure-retail`. |
| AW-06 | `/health/analytics` endpoint for Aspire health probing. |
| AW-07 | No reference to harness Router.Api endpoints or harness port 5117. |

### 6.9 AppHost (updated Aspire orchestrator)

| ID    | Requirement |
|-------|-------------|
| AH-01 | Registers all six application resources at their fixed ports and the OTel Collector as an infrastructure resource (see §5.5). |
| AH-02 | Injects `TelemetryApi__BaseUrl` (= Analytics.Api endpoint) into Analytics.Web and ProxiesTestApp. The three proxies do **not** receive `AnalyticsApi__BaseUrl` — they emit OTLP only. |
| AH-03 | Configures the OTel Collector with: OTLP receiver (all proxies + Analytics.Api forward spans here), Aspire Dashboard exporter, and Analytics.Api ingestion exporter. |
| AH-04 | `analytics-web.WaitFor(analytics-api)`. |
| AH-05 | `FoundryProxy` secrets remain in the FoundryProxy project's User Secrets store, not in AppHost. |
| AH-06 | Proxies.AppHost has no hard dependency on a running harness. |

---

## 7. Security and Privacy Requirements

### 7.1 Secret Handling

- **S-01.** `Foundry:ApiKey` and `Foundry:Endpoint` are stored exclusively in .NET User Secrets (`dotnet user-secrets set`). They are never in `appsettings.json` or committed to source control.
- **S-02.** `appsettings.json` files must contain only empty-string placeholders for secrets, clearly marked with comments.
- **S-03.** The AppHost must never hold API keys as Aspire parameters. FoundryProxy loads its own secrets from its own User Secrets store.
- **S-04.** No API keys appear in logs, health responses, or OTel span tags. Health endpoints may expose the target host name (e.g. `myresource.openai.azure.com`) but never keys.
- **S-05.** `Analytics.Api` optional bearer-token authentication (`Analytics:ApiKey`) is gated by the open decision in §12.

### 7.2 Prompt Privacy

- **S-06.** No proxy persists the content of user messages. The `CopilotMessageExtractor` is used only for log output (at `Information` level) — it does not forward extracted text to Analytics.Api.
- **S-07.** Analytics.Api stores only: timestamp, proxy name, provider, model name, trace/span IDs, HTTP status code, input token count, output token count, total token count. No message text is accepted in the ingest payload.
- **S-08.** Analytics.Web renders no message text. All data shown is aggregated counts and cost estimates.

### 7.3 Cost Estimates

- **S-09.** USD estimates shown in Analytics.Web are labeled as estimates for planning purposes only. They are derived from Azure Retail Prices API data and are not billing records. The disclaimer string from `AA-12` must appear on every page that shows USD values.
- **S-10.** Local-only providers (OllamaProxy, FoundryLocalProxy) show token counts only; USD estimate fields are `null`/unavailable, with reason `"local-provider-no-rate"`.

---

## 8. Quality Attributes and Engineering Conventions

### 8.1 Platform and Framework

- **Q-01.** Target framework: `net10.0` for all projects.
- **Q-02.** All web projects use ASP.NET Core Minimal API (no MVC controllers).
- **Q-03.** All UI projects use Blazor Server with interactive server render mode.
- **Q-04.** Aspire: `Aspire.Hosting` for AppHost; `Microsoft.Extensions.ServiceDefaults` pattern via `Proxies.ServiceDefaults`.
- **Q-05.** EF Core with SQLite provider and Aspire Community Toolkit SQLite resource for local dev.
- **Q-06.** NuGet versions managed centrally via `Directory.Packages.props` (Central Package Management).

### 8.2 Code Style

- **Q-07.** File-scoped namespaces throughout.
- **Q-08.** Modern C# features: records, primary constructors, pattern matching, `ArgumentNullException.ThrowIfNull`.
- **Q-09.** Async-only I/O. `ConfigureAwait` not required (application code, not library).
- **Q-10.** `IHttpClientFactory` for all outbound HTTP clients. No `new HttpClient()`.
- **Q-11.** Strongly-typed `IOptions<T>` for all configuration sections.
- **Q-12.** Dependency injection everywhere. No service locator.

### 8.3 Observability

- **Q-13.** Every proxy and API service must call `AddProxiesServiceDefaults()` (or equivalent) at startup.
- **Q-14.** Every LLM request must produce an `LlmActivity` span with `gen_ai.*` attributes per OTel GenAI semantic conventions.
- **Q-15.** Token usage histogram `gen_ai.client.token.usage` (unit: `token`) must be emitted for input and output tokens when known.
- **Q-16.** Health endpoint at `/health` returning structured JSON.

### 8.4 Testing

- **Q-17.** Unit tests for all logic in `Proxies.Common` (CopilotMessageExtractor, GenAiUsageTelemetry): every public method, every edge case.
- **Q-18.** Unit tests for Analytics.Api domain logic (UsageCostEstimator, UsagePricingCatalogStore, retention policy, Azure Retail Prices mapping).
- **Q-19.** Integration tests for Analytics.Api endpoints using `WebApplicationFactory<Program>` with an in-memory SQLite database.
- **Q-20.** Integration tests for Analytics.Web using `WebApplicationFactory<Program>` with a mock `IUsageTelemetryApiClient`.
- **Q-21.** All test projects use xUnit.
- **Q-22.** No skipped tests without a `// TODO: [reason]` comment and a linked GitHub issue.

### 8.5 Documentation

- **Q-23.** Each proxy project must have a `README.md` with: purpose, prerequisites, `dotnet run` instructions, VS Code BYOK snippet, fixed port.
- **Q-24.** Each new project (`Analytics.Api`, updated `Analytics.Web`, updated `AppHost`) must have a `README.md`.
- **Q-25.** `docs/` must contain at minimum: this PRD, an architecture diagram (text-only), and a migration notes file.
- **Q-26.** Any public API with non-obvious behavior must have XML doc comments.

### 8.6 Build

- **Q-27.** `dotnet build` at solution root must succeed with zero warnings (treat-warnings-as-errors in `Directory.Build.props`).
- **Q-28.** `dotnet test` at solution root must pass 100% of tests.
- **Q-29.** No `.http` files or test scripts that depend on a running harness.

---

## 9. Migration Scope from ElBruno.CopilotHarness

### 9.1 Components to Move (copy and adapt, source remains unchanged)

| Source location (read-only) | Target location | Change type |
|---|---|---|
| `src/proxies/Proxies.Common/` | `src/proxies/Proxies.Common/` | Copy as-is, update namespace if needed |
| `src/proxies/Proxies.ServiceDefaults/` | `src/proxies/Proxies.ServiceDefaults/` | Copy as-is |
| `src/proxies/OllamaProxy/` | `src/proxies/OllamaProxy/` | Copy; verify OTLP export wiring (OP-06) |
| `src/proxies/FoundryProxy/` | `src/proxies/FoundryProxy/` | Copy; verify OTLP export wiring (FP-07) |
| `src/proxies/FoundryLocalProxy/` | `src/proxies/FoundryLocalProxy/` | Copy; verify OTLP export wiring (FL-06) |
| `src/proxies/ProxiesTestApp/` | `src/proxies/ProxiesTestApp/` | Copy as-is |
| `src/proxies/AppHost/` | `src/AppHost/` | Rewrite: add Analytics.Api, remove harness params |
| `src/harness/ElBruno.CopilotHarness.Analytics.Web/` | `src/analytics/Analytics.Web/` | Copy; retarget to Analytics.Api (remove harness Router.Api dependency) |
| `src/tests/Proxies.Common.Tests/` | `tests/Proxies.Common.Tests/` | Copy as-is |

### 9.2 Components to Extract (new projects, logic extracted from harness)

| Harness source (read-only, for logic reference) | New target project | What to extract |
|---|---|---|
| `Router.Api/Admin/AdminEndpoints.UsageTelemetry.cs` | `Analytics.Api` | All `/admin/telemetry/usage/*` endpoints, renamed to `/usage/*` |
| `Router.Api/Admin/UsagePricingRefreshService.cs` | `Analytics.Api` | Azure Retail Prices refresh service, unchanged |
| `Router.Api/Admin/AdminUsageTelemetryContracts.cs` | `Analytics.Api` | Request/response contracts |
| `Router.Core/Persistence/UsageTelemetryEntity.cs` | `Analytics.Api` | EF Core entity |
| `Router.Core/Persistence/UsageTelemetryStore.cs` | `Analytics.Api` | Store implementation |
| `Router.Core/Persistence/UsageTelemetryContracts.cs` | `Analytics.Api` | Store interface contracts |
| `Router.Core/Persistence/UsagePricingCardEntity.cs` | `Analytics.Api` | EF Core entity |
| `Router.Core/Persistence/UsagePricingCatalogStore.cs` | `Analytics.Api` | Store implementation |
| `Router.Core/Persistence/UsagePricingContracts.cs` | `Analytics.Api` | Store interface contracts |
| `Router.Core/Persistence/UsageCostEstimator.cs` | `Analytics.Api` | Cost estimator (pure logic) |
| `Router.Api/UsageTelemetryAnalyticsOptions.cs` | `Analytics.Api` | Options class |
| `Router.Core/Persistence/HarnessDbContext.cs` | `Analytics.Api` | New `AnalyticsDbContext` (subset of entities) |
| `Router.Core/Persistence/Migrations/` | `Analytics.Api` | New migrations (fresh EF history, not harness migrations) |

### 9.3 Components That Must Remain in ElBruno.CopilotHarness (not moved)

The following components are harness-specific and must NOT be extracted:

- `Router.Api` (model routing, rules engine, MAF agents)
- `Router.Core` (routing configuration stores, `HarnessDbContext` routing tables)
- `Admin.Web` (setup wizard, model registry, rules editor)
- `AppHost` (harness AppHost with full service graph)
- `Judge.Web`, `Evaluation.Worker`, `Phase8.*`
- Harness telemetry (`GenAiTelemetry.cs` in Router.Api — this is harness-specific; the proxies use `LlmActivity` in Proxies.ServiceDefaults)

### 9.4 What Changes in ElBruno.CopilotHarness

During all development and delivery phases, `ElBruno.CopilotHarness` is **read-only**. No files in that repository are modified. Harness users who also run the new proxies can optionally point the harness `Analytics.Web` at the new `Analytics.Api`, but this is not required.

**Final extraction cleanup (post-release):** Once all migrated components are validated in this repository, a separate cleanup PR to `ElBruno.CopilotHarness` will remove the proxy source files that have been fully migrated and add a cross-link to `ElBruno.LLMProxies`. This cleanup is out of scope for the phased delivery plan below and occurs only after Phase 5 is complete.

---

## 10. Phased Delivery Plan

Every phase completion gate requires **all** of the following before the phase is considered done:
- ✅ All new and migrated code compiles with zero warnings.
- ✅ All unit tests for phase scope pass.
- ✅ All integration tests for phase scope pass.
- ✅ `docs/` updated for all new or changed behavior.
- ✅ No `// TODO:` comments remaining in phase scope without a linked issue.
- ✅ `dotnet build` and `dotnet test` succeed from solution root.

---

### Phase 0 — Repository Bootstrap

**Goal:** Establish the repository skeleton. No production logic yet.

**Deliverables:**
- Repository initialized with `global.json` (.NET 10), `Directory.Build.props` (treat-warnings-as-errors, nullable enabled, implicit usings), `Directory.Packages.props` (CPM stubs), `ElBruno.LLMProxies.slnx`.
- Empty placeholder projects created for all eight target projects (compiling, no logic).
- `README.md` at root describing the product.
- `docs/PRD.md` (this file) committed.
- CI: `dotnet build` passes.

**Completion gate:** `dotnet build` succeeds at solution root with zero projects emitting warnings.

---

### Phase 1 — Migrate Shared Libraries and Proxies

**Goal:** All three proxies and their shared libraries run standalone and pass their existing tests.

**Deliverables:**
- `Proxies.Common` migrated with all types.
- `Proxies.ServiceDefaults` migrated with all extensions.
- `OllamaProxy`, `FoundryProxy`, `FoundryLocalProxy` migrated (no Analytics.Api push yet — that is Phase 3).
- `ProxiesTestApp` migrated.
- `Proxies.Common.Tests` migrated; all tests pass.
- Each proxy has its `README.md` updated for this repository.

**Completion gate:** `dotnet test tests/Proxies.Common.Tests` passes. Each proxy runs standalone with `dotnet run` from its folder.

---

### Phase 2 — Migrate Analytics.Web (Read-Only, Harness-Connected)

**Goal:** `Analytics.Web` compiles and runs in the new repository. At this phase it still calls the harness Router.Api (5117) as its backend — the harness connection is replaced in Phase 3.

**Deliverables:**
- `Analytics.Web` migrated from `src/harness/ElBruno.CopilotHarness.Analytics.Web/`.
- No harness project references. `TelemetryApi:BaseUrl` config drives backend URL.
- `Analytics.Web.Tests` project created; basic smoke tests pass (mock API client).
- Health endpoint `/health/analytics` works.

**Completion gate:** `dotnet build` succeeds. `Analytics.Web` starts with `dotnet run` and reaches harness Router.Api when configured.

---

### Phase 3 — Build Analytics.Api

**Goal:** Standalone `Analytics.Api` is functional; proxies push events to it; Analytics.Web reads from it.

**Deliverables:**
- `Analytics.Api` project created with all endpoints from §6.7.
- OTLP-compatible ingestion endpoint implemented; OTel Collector configured to export `gen_ai.*` span data to it.
- `AnalyticsDbContext` with `UsageTelemetryEntity` and `UsagePricingCardEntity`.
- EF Core migrations generated and checked in.
- `UsageCostEstimator` implemented (pure logic, unit-testable).
- `UsagePricingRefreshService` implemented (Azure Retail Prices API fetch, weekly automatic schedule, audited manual override preservation).
- Three proxies confirmed to emit OTLP spans with complete `gen_ai.*` attributes; **no direct HTTP calls to Analytics.Api from proxies**.
- `Analytics.Web` retargeted from harness Router.Api to `Analytics.Api` (`TelemetryApi:BaseUrl` updated in AppHost injection).
- `Analytics.Api.Tests`: unit tests for domain logic + integration tests for all endpoints.
- Updated `Analytics.Web.Tests`: integration tests targeting the new Analytics.Api contract.

**Completion gate:** End-to-end flow works: VS Code → Proxy → OTel span → OTel Collector → Analytics.Api ingested → Analytics.Web shows data. All tests pass.

---

### Phase 4 — AppHost Integration and Aspire Observability

**Goal:** All six services orchestrated by the Aspire AppHost; OTel fan-out to Aspire Dashboard works.

**Deliverables:**
- `AppHost` updated to register all six application resources with correct port assignments, plus the OTel Collector infrastructure resource (§5.5).
- OTel Collector configuration checked in: OTLP receiver, Aspire Dashboard exporter, Analytics.Api ingestion exporter.
- `analytics-web.WaitFor(analytics-api)` correctly set.
- Aspire Dashboard shows traces from all three proxies with `gen_ai.*` tags.
- `gen_ai.client.token.usage` histogram visible in Aspire Metrics tab.
- `AppHost` has no reference to harness project or port 5117.
- `AppHost/README.md` with startup instructions.

**Completion gate:** `dotnet run` in `src/AppHost` starts all six services. Aspire Dashboard is reachable. Analytics.Web shows token data after sending a chat request through any proxy.

---

### Phase 5 — Documentation, Hardening, and Release Readiness

**Goal:** Repository is externally releasable.

**Deliverables:**
- All proxy and analytics project READMEs reviewed and accurate.
- `docs/Architecture.md` text diagram checked in.
- `docs/MigrationNotes.md` describing what was extracted from the harness and what changed.
- `docs/RunBook.md` with step-by-step startup, secrets setup, and troubleshooting.
- Security review: no secrets in git history, `dotnet user-secrets` instructions tested.
- Performance: proxy request latency is unaffected by Analytics.Api unavailability because the OTel SDK batch exporter is asynchronous and non-blocking; validate this with a latency benchmark or integration test.
- All `// TODO:` comments resolved or linked to GitHub issues.
- `LICENSE` file present and correct.

**Completion gate:** External contributor can clone, run `dotnet build`, and start the AppHost following only the root `README.md` instructions. All tests pass.

---

## 11. Acceptance Criteria and Definition of Done

### 11.1 Repository Acceptance Criteria

| AC  | Criterion |
|-----|-----------|
| AC-01 | `git clone` + `dotnet build` succeeds from solution root with zero warnings. |
| AC-02 | `dotnet test` from solution root reports 100% pass rate. |
| AC-03 | No project contains a `ProjectReference` to any `ElBruno.CopilotHarness.*` project. |
| AC-04 | No `PackageReference` or import references harness assemblies. |
| AC-05 | `dotnet run` from `src/proxies/OllamaProxy` starts successfully on port 5099. |
| AC-06 | `dotnet run` from `src/proxies/FoundryProxy` starts successfully on port 5100 (secrets required for full function). |
| AC-07 | `dotnet run` from `src/proxies/FoundryLocalProxy` starts on port 5101, downloads and loads phi-4-mini on first run. |
| AC-08 | `dotnet run` from `src/analytics/Analytics.Api` starts; `GET /health` returns 200. |
| AC-09 | `dotnet run` from `src/analytics/Analytics.Web` starts; dashboard loads; `/health/analytics` returns 200. |
| AC-10 | `dotnet run` from `src/AppHost` starts all six services; Aspire dashboard visible. |
| AC-11 | VS Code Copilot BYOK configured to http://localhost:5099 completes a chat request; token usage appears in Analytics.Web. |
| AC-12 | "Refresh Azure Retail Prices" in Analytics.Web triggers `POST /usage/pricing/refresh/azure-retail`; pricing cards appear. |
| AC-13 | No user message text appears in Analytics.Api database or Analytics.Web UI. |
| AC-14 | USD estimate disclaimer appears on every Analytics.Web page showing dollar amounts. |

### 11.2 Definition of Done (per Phase)

A phase is **done** when:
1. All deliverables listed for that phase are implemented and committed.
2. All existing tests continue to pass (no regressions).
3. New tests for the phase scope are written and pass.
4. Documentation for the phase scope is updated.
5. A phase-level gate review is recorded (can be a GitHub PR merge with approval).
6. No phase-scoped `// TODO:` comments remain.

---

## 12. Open Decisions and Risks

| ID   | Item | Owner | Status |
|------|------|-------|--------|
| OD-01 | **Analytics.Api port.** The AppHost comment section assigns port 5110 as a suggestion. This must be confirmed before Phase 4 so all proxy `appsettings.json` defaults can be set. | Lead | Open |
| OD-02 | **Analytics.Api authentication.** Bearer token API key (opt-in, similar to harness `TelemetryApiApiKey` pattern) or unauthenticated for Phase 1? Unauthenticated with localhost binding is acceptable for local dev. | Lead | Open |
| OD-03 | **OTel Collector fan-out — DECIDED 2026-07-11; updated 2026-07-12.** The OTel Collector fan-out remains the required architecture for **`full` telemetry mode**. AppHost default mode is `lite` (no collector container required) so local runs do not require Docker/Podman. In `full` mode, proxies emit OTLP once to the Collector and the Collector fans out to the Aspire Dashboard and the Analytics.Api ingestion endpoint. Direct per-request HTTP POSTs from proxies to Analytics.Api are explicitly **not** used. | Bruno Capuano | **Closed — dual mode (`lite` default, `full` collector fan-out)** |
| OD-04 | **Analytics.Api ingestion protocol detail.** Confirm whether Analytics.Api exposes a native OTLP receiver (`POST /v1/traces`, protobuf or JSON) or the OTel Collector calls a purpose-built HTTP endpoint. Either is acceptable; the decision affects only Analytics.Api's ingestion implementation, not the proxy code. | Analytics/data agent | Open |
| OD-05 | **FoundryProxy: sampling-params stripping behavior for gpt-5.x models.** `StripUnsupportedSamplingParams` defaults to `true`. This behavior should be documented and tested explicitly given gpt-5.x's temperature constraint. | Proxy/backend agent | Open |
| OD-06 | **Analytics.Api: SQLite file path and connection string.** Default: `App_Data/usage-telemetry.db` relative to the project; configurable via `Analytics:ConnectionStrings:Analytics`. Confirmation of path needed before Phase 3 migration. | Analytics/data agent | Open |
| OD-07 | **Retention policy defaults.** Recommended: enabled, 90-day retention. Confirm before Phase 3. | Analytics/data agent | Open |
| R-01 | **Foundry Local model download on first run.** phi-4-mini is ~2.5 GB. CI test environments may not have the model cached or may lack internet. Integration tests for FoundryLocalProxy should use mocks or be tagged `[Trait("Category", "RequiresFoundryLocal")]`. | Testing/docs agent | Mitigated |
| R-02 | **Azure Retail Prices API availability.** The pricing refresh endpoint (`prices.azure.com`) is a live external dependency. Integration tests must mock this call. | Analytics/data agent | Mitigated |
| R-03 | **EF Core migration divergence.** Analytics.Api will have its own `AnalyticsDbContext` with a fresh migration history. If harness Router.Core adds schema changes after extraction, the two databases diverge intentionally. This is expected and acceptable. | Analytics/data agent | Accepted |

---

## 13. Squad Initialization Context

This section provides role recommendations for initializing a Squad team to execute this PRD.

### Suggested Roles

| Role | Domains | Phase Ownership |
|------|---------|-----------------|
| **Lead Architect** | Cross-cutting decisions, architecture review, phase gate sign-off, PR approval | All phases |
| **Proxy and Backend Engineer** | OllamaProxy, FoundryProxy, FoundryLocalProxy, Proxies.Common, OTel span completeness, gen_ai.* attribute coverage | Phase 1, Phase 3 (proxy verification) |
| **Aspire and OTel Engineer** | AppHost orchestration, OTel Collector configuration, Proxies.ServiceDefaults, LlmActivity, OTLP fan-out wiring, health endpoints, Aspire dashboard validation | Phase 1 (SD), Phase 4 |
| **Analytics and Data Engineer** | Analytics.Api, EF Core schema, migrations, UsageTelemetryStore, UsagePricingCatalogStore, UsageCostEstimator, retention, Azure Retail Prices refresh | Phase 3 (API side) |
| **Frontend Engineer** | Analytics.Web (Blazor), ProxiesTestApp (Blazor), dashboard components, pricing card UI, disclaimer rendering | Phase 2, Phase 3 (web side) |
| **Testing and Docs Engineer** | Proxies.Common.Tests, Analytics.Api.Tests, Analytics.Web.Tests, READMEs, Architecture.md, MigrationNotes.md, RunBook.md | All phases (trailing each implementing phase by one sprint) |

### Key Conventions to Communicate to Squad

1. **Source repository is read-only during all delivery phases.** No changes to `C:\src\ElBruno.CopilotHarness` until the final extraction cleanup PR after Phase 5. All work happens in `C:\src\ElBruno.LLMProxies`.
2. **No harness project references.** If a compiler error requires a harness reference, the design is wrong. Inline the logic instead.
3. **Ports are fixed.** OllamaProxy: 5099, FoundryProxy: 5100, FoundryLocalProxy: 5101, Analytics.Web: 5103. Analytics.Api port: pending OD-01.
4. **Analytics does not see prompt text.** Any code that forwards user message content to analytics should be rejected in code review.
5. **USD estimates carry a mandatory disclaimer.** The exact string from AA-12 must appear on every UI surface showing dollar amounts.
6. **Phase gates are strict.** No phase is done until all tests pass and docs are updated. Partial phases are not merged.

---

*End of PRD — ElBruno.LLMProxies v1.0*
