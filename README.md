# ElBruno.LLMProxies

[![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet)](https://dotnet.microsoft.com/download/dotnet/10.0)
[![Aspire](https://img.shields.io/badge/Aspire-13.4-blueviolet?logo=microsoft)](https://aspire.dev)
[![License MIT](https://img.shields.io/badge/license-MIT-green)](LICENSE)
[![GitHub stars](https://img.shields.io/github/stars/elbruno/ElBruno.LLMProxies?style=social)](https://github.com/elbruno/ElBruno.LLMProxies)

## OpenAI-compatible BYOK proxies with usage analytics for VS Code Copilot

`ElBruno.LLMProxies` is a standalone .NET 10 repo with three proxy services (Ollama, Foundry cloud, Foundry Local), an analytics API + web dashboard, and an Aspire AppHost that runs the full graph together.

## Intro demo and live materials

- Published GitHub Pages site: https://elbruno.github.io/ElBruno.LLMProxies/
- 5-minute presentation deck (light theme): https://elbruno.github.io/ElBruno.LLMProxies/presentation/llmproxies-5min-light.html
- Demo outline source: [docs/materials/5min-demo-light-theme.md](docs/materials/5min-demo-light-theme.md)

## Components

| Component | Path | Default Port | Purpose |
|---|---|---|---|
| OllamaProxy | `src/proxies/OllamaProxy` | `5099` | OpenAI-compatible proxy for local Ollama |
| FoundryProxy | `src/proxies/FoundryProxy` | `5100` | OpenAI-compatible proxy for Azure AI Foundry / Azure OpenAI |
| FoundryLocalProxy | `src/proxies/FoundryLocalProxy` | `5101` | OpenAI-compatible proxy for Microsoft Foundry Local |
| Analytics.Api | `src/analytics/Analytics.Api` | `5110` | Usage ingestion (`/v1/traces`) and analytics endpoints (`/usage/*`) |
| Analytics.Web | `src/analytics/Analytics.Web` | `5103` | Blazor dashboard for usage and pricing views |
| ProxiesTestApp | `src/proxies/ProxiesTestApp` | dynamic | Test UI (health, chat, side-by-side comparison) |
| AppHost | `src/AppHost` | Aspire-managed | Orchestrates the complete stack |

## Repository layout

- `src/proxies/` — proxies, shared libraries, and test app
- `src/analytics/` — analytics API and web dashboard
- `src/AppHost/` — Aspire orchestration entry point
- `tests/` — unit and integration tests
- `docs/` — architecture, migration notes, runbook, and PRD

## Prerequisites

- .NET SDK **10.0.301** (`global.json`)
- Aspire CLI (for AppHost orchestration)
- Docker or Podman only when running telemetry in `full` mode
- Optional runtimes:
  - Ollama (for `OllamaProxy`)
  - Azure AI Foundry credentials (for `FoundryProxy`)
  - Foundry Local runtime (for `FoundryLocalProxy`)

## Build and test

```powershell
dotnet restore .\ElBruno.LLMProxies.slnx
dotnet build .\ElBruno.LLMProxies.slnx -c Debug
dotnet test .\ElBruno.LLMProxies.slnx -c Debug
```

## Run with Aspire

`lite` mode (default, no collector container; proxies export OTLP directly to `Analytics.Api`):

```powershell
aspire start --apphost .\src\AppHost\AppHost.csproj --non-interactive
```

`full` mode (enables OpenTelemetry Collector fan-out to dashboard + analytics API):

```powershell
$env:Parameters__TelemetryMode='full'
aspire start --apphost .\src\AppHost\AppHost.csproj --non-interactive
```

## FoundryProxy secrets setup

`FoundryProxy` requires endpoint, API key, and deployment via .NET user secrets:

```powershell
dotnet user-secrets --project .\src\proxies\FoundryProxy\FoundryProxy.csproj set "Foundry:Endpoint" "https://<your-resource>.openai.azure.com"
dotnet user-secrets --project .\src\proxies\FoundryProxy\FoundryProxy.csproj set "Foundry:ApiKey" "<your-key>"
dotnet user-secrets --project .\src\proxies\FoundryProxy\FoundryProxy.csproj set "Foundry:Deployment" "gpt-4o-mini"
```

## Proxy guides

- [OllamaProxy README](src/proxies/OllamaProxy/README.md)
- [FoundryProxy README](src/proxies/FoundryProxy/README.md)
- [FoundryLocalProxy README](src/proxies/FoundryLocalProxy/README.md)

## Documentation

- [Architecture](docs/Architecture.md)
- [Migration Notes](docs/MigrationNotes.md)
- [RunBook](docs/RunBook.md)
- [PRD](docs/PRD.md)

## License

MIT — see [LICENSE](LICENSE).

## About the Author

Hi! I'm **ElBruno** 🧡, building practical .NET and AI projects.

- 💻 **Blog**: [ElBruno.com](https://elbruno.com)
- 📺 **YouTube**: [youtube.com/elbruno](https://www.youtube.com/elbruno)
- 🔗 **LinkedIn**: [@elbruno](https://www.linkedin.com/in/elbruno/)
- 𝕏 **Twitter**: [@elbruno](https://www.x.com/elbruno/)
- 📻 **Podcast**: [No Tienen Nombre](https://notienenombre.com)
