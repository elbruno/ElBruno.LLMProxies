# Project Context

- **Owner:** Bruno Capuano
- **Project:** ElBruno.LLMProxies
- **PRD:** `docs/PRD.md`
- **Stack:** .NET 10, ASP.NET Core, Blazor Server, .NET Aspire, OpenTelemetry, EF Core, SQLite
- **Description:** Standalone .NET 10 OpenAI-compatible proxy services with extracted analytics and Aspire orchestration, decoupled from ElBruno.CopilotHarness.
- **Baseline Commit:** 83bc54f — feat: bootstrap LLM proxies platform
- **Created:** 2026-07-12T08:55:56.800-04:00
- **Phase Context:** Confirmed Init Mode Phase 2

## Learnings

- 2026-07-12T08:55:56.800-04:00 — Bruno Capuano requested Squad v0.10.0 initialization in `C:\src\ElBruno.LLMProxies` only; `C:\src\ElBruno.CopilotHarness` stays read-only.
- 2026-07-12T08:55:56.800-04:00 — Product direction from the PRD: deliver three standalone OpenAI-compatible proxies, `Analytics.Api`, `Analytics.Web`, and an Aspire AppHost with OTel Collector fan-out.
- 2026-07-12T08:55:56.800-04:00 — Repository baseline is `83bc54f — feat: bootstrap LLM proxies platform` and no git remote exists by design.
- 2026-07-12T08:55:56.800-04:00 — Owns decisions maintenance, session and orchestration logs, and cross-agent sharing; for this repo init, direct local writes are the safe fallback because target-bound state tooling is not proven.
