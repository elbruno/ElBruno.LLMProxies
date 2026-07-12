# ElBruno.LLMProxies

[![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet)](https://dotnet.microsoft.com/download/dotnet/10.0)
[![Aspire](https://img.shields.io/badge/Aspire-13.4-blueviolet?logo=microsoft)](https://aspire.dev)
[![License MIT](https://img.shields.io/badge/license-MIT-green)](LICENSE)

GitHub repository: **https://github.com/elbruno/ElBruno.LLMProxies**

Standalone OpenAI-compatible BYOK proxies plus usage analytics:

- **OllamaProxy** (`:5099`)
- **FoundryProxy** (`:5100`)
- **FoundryLocalProxy** (`:5101`)
- **Analytics.Api** (`:5110`)
- **Analytics.Web** (`:5103`)
- **ProxiesTestApp** (dynamic)

## Repository layout

- `src/proxies/` — proxy services + shared libraries + test app
- `src/analytics/` — usage API + analytics dashboard
- `src/AppHost/` — Aspire orchestration for the full graph
- `tests/` — unit/integration tests
- `docs/` — architecture, migration notes, runbook, PRD

## Build and test

```powershell
dotnet restore .\ElBruno.LLMProxies.slnx
dotnet build .\ElBruno.LLMProxies.slnx -c Debug
dotnet test .\ElBruno.LLMProxies.slnx -c Debug
```

## Run with Aspire

```powershell
aspire start --apphost .\src\AppHost\AppHost.csproj --non-interactive
```

## Documentation

- [Architecture](docs/Architecture.md)
- [Migration Notes](docs/MigrationNotes.md)
- [RunBook](docs/RunBook.md)
- [PRD](docs/PRD.md)
