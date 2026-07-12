# Project Context

- **Owner:** Bruno Capuano
- **Project:** ElBruno.LLMProxies
- **PRD:** `docs/PRD.md`
- **Stack:** .NET 10, ASP.NET Core, Blazor Server, .NET Aspire, OpenTelemetry, EF Core, SQLite
- **Description:** Standalone .NET 10 OpenAI-compatible proxy services with extracted analytics and Aspire orchestration, decoupled from ElBruno.CopilotHarness.
- **Baseline Commit:** 1329d6b — docs: add GitHub repository link to README
- **Created:** 2026-07-12T11:38:31.831-04:00
- **Phase Context:** Aspire orchestration remains primary; Docker usage must be developer-selected, not mandatory.

## Learnings

- 2026-07-12T11:38:31.831-04:00 — Added to validate all Aspire decisions against official documentation and reduce Docker coupling risks.
- 2026-07-12T11:38:31.831-04:00 — Local developer experience should support Aspire orchestration in both container-enabled and container-optional modes.
