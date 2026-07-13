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
| Tank | Aspire Expert | `.squad/agents/tank/charter.md` | ✅ Active |
| Switch | Developer Experience Engineer | `.squad/agents/switch/charter.md` | ✅ Active |
| Seraph | DevRel & Storytelling Engineer | `.squad/agents/seraph/charter.md` | ✅ Active |
| Link | Tester | `.squad/agents/link/charter.md` | ✅ Active |
| Scribe | Session Logger | `.squad/agents/scribe/charter.md` | 📋 Silent |
| Ralph | Work Monitor | `.squad/agents/ralph/charter.md` | 🔄 Monitor |
| Rai | RAI Reviewer | `.squad/agents/rai/charter.md` | 🛡️ RAI |


## Coding Agent

<!-- copilot-auto-assign: false -->

| Name | Role | Charter | Status |
|------|------|---------|--------|
| @copilot | Coding Agent | — | 🤖 Coding Agent |

### Capabilities

**🟢 Good fit — auto-route when enabled:**
- Bug fixes with clear reproduction steps
- Test coverage (adding missing tests, fixing flaky tests)
- Lint/format fixes and code style cleanup
- Dependency updates and version bumps
- Small isolated features with clear specs
- Boilerplate/scaffolding generation
- Documentation fixes and README updates

**🟡 Needs review — route to @copilot but flag for squad member PR review:**
- Medium features with clear specs and acceptance criteria
- Refactoring with existing test coverage
- API endpoint additions following established patterns
- Migration scripts with well-defined schemas

**🔴 Not suitable — route to squad member instead:**
- Architecture decisions and system design
- Multi-system integration requiring coordination
- Ambiguous requirements needing clarification
- Security-critical changes (auth, encryption, access control)
- Performance-critical paths requiring benchmarking
- Changes requiring cross-team discussion

## Project Context

- **Owner:** Bruno Capuano
- **PRD:** `docs/PRD.md`
- **Stack:** .NET 10, ASP.NET Core, Blazor Server, .NET Aspire, OpenTelemetry, EF Core, SQLite
- **Description:** Standalone .NET 10 OpenAI-compatible proxy services with extracted analytics and Aspire orchestration, decoupled from ElBruno.CopilotHarness.
- **Source Commit Context:** 83bc54f — feat: bootstrap LLM proxies platform
- **Phase Context:** Confirmed Init Mode Phase 2; PRD Phase 2 centers on Analytics.Web running in this repo with a config-driven backend URL.
- **Remote:** No git remote exists by design for this repository initialization.
- **Created:** 2026-07-12T08:55:56.800-04:00
