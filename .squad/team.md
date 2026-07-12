# Squad Team

> Standalone .NET 10 OpenAI-compatible proxy services with extracted analytics and Aspire orchestration, decoupled from ElBruno.CopilotHarness.

## Coordinator

| Name | Role | Notes |
|------|------|-------|
| Squad | Coordinator | Routes work, protects PRD alignment, and enforces reviewer and phase-gate handoffs. |

## Members

| Name | Role | Charter | Status |
|------|------|---------|--------|
| Morpheus | Lead | `.squad/agents/morpheus/charter.md` | ✅ Active |
| Neo | Backend Dev | `.squad/agents/neo/charter.md` | ✅ Active |
| Trinity | Frontend Dev | `.squad/agents/trinity/charter.md` | ✅ Active |
| Dozer | Platform Engineer | `.squad/agents/dozer/charter.md` | ✅ Active |
| Link | Tester | `.squad/agents/link/charter.md` | ✅ Active |
| Scribe | Session Logger | `.squad/agents/scribe/charter.md` | 📋 Silent |
| Ralph | Work Monitor | `.squad/agents/ralph/charter.md` | 🔄 Monitor |
| Rai | RAI Reviewer | `.squad/agents/rai/charter.md` | 🛡️ RAI |

## Project Context

- **Owner:** Bruno Capuano
- **PRD:** `docs/PRD.md`
- **Stack:** .NET 10, ASP.NET Core, Blazor Server, .NET Aspire, OpenTelemetry, EF Core, SQLite
- **Description:** Standalone .NET 10 OpenAI-compatible proxy services with extracted analytics and Aspire orchestration, decoupled from ElBruno.CopilotHarness.
- **Source Commit Context:** 83bc54f — feat: bootstrap LLM proxies platform
- **Phase Context:** Confirmed Init Mode Phase 2; PRD Phase 2 centers on Analytics.Web running in this repo with a config-driven backend URL.
- **Remote:** No git remote exists by design for this repository initialization.
- **Created:** 2026-07-12T08:55:56.800-04:00
