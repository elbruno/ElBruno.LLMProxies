# Work Routing

How ElBruno.LLMProxies work is routed across the confirmed Matrix squad.

## Routing Table

| Work Type | Route To | Examples |
|-----------|----------|----------|
| Architecture, phase gates, code review, trade-offs | Morpheus | PRD alignment, extraction boundaries, phase sign-off, reviewer decisions |
| Proxy backends, Analytics.Api, pricing, persistence | Neo | OpenAI-compatible proxy behavior, usage ingestion, SQLite models, pricing refresh logic |
| Blazor analytics experience and UI contracts | Trinity | Analytics.Web pages, dashboard components, API client wiring, disclaimer surfaces |
| Aspire, OTel Collector, service defaults, operations | Dozer | AppHost wiring, OTLP fan-out, health endpoints, startup/runtime operations |
| Aspire architecture correctness and official guidance validation | Tank | Validate AppHost and Aspire CLI decisions against https://aspire.dev documentation, review orchestration trade-offs |
| Developer experience, README, docs UX, visual assets | Switch | README rewrites, onboarding flow, screenshots, badges, docs structure, quickstart clarity |
| DevRel, storytelling, docs narrative, supporting materials and live-demo topic planning | Seraph | README/docs narrative alignment, workshop flow outlines, live slides topic planning, onboarding message clarity |
| Testing, integration coverage, runtime verification | Link | Unit/integration tests, smoke checks, regression coverage, phase validation |
| Backlog monitoring and next-work nudges | Ralph | Queue scans, local backlog review, stalled work detection, follow-up routing |
| Session logging and decision consolidation | Scribe | `.squad/log/`, `.squad/decisions.md`, `.squad/orchestration-log/`, cross-agent history sync |
| RAI review | Rai | Credential scanning, privacy review, prompt/telemetry safety, user-facing content review |

## Issue Routing

| Label | Action | Who |
|-------|--------|-----|
| `squad` | Triage the work and map it to the right member when remote issue tracking exists | Morpheus |
| `squad:morpheus` | Pick up architecture or review work | Morpheus |
| `squad:neo` | Pick up backend and analytics API work | Neo |
| `squad:trinity` | Pick up Blazor and frontend work | Trinity |
| `squad:dozer` | Pick up platform and observability work | Dozer |
| `squad:tank` | Pick up Aspire architecture validation work | Tank |
| `squad:switch` | Pick up developer experience and docs UX work | Switch |
| `squad:seraph` | Pick up storytelling and supporting material planning work | Seraph |
| `squad:link` | Pick up testing and validation work | Link |
| `squad:rai` | Pick up RAI review work | Rai |

Current state: no remote exists by design, so label automation is dormant until a remote is intentionally added.

## Rules

1. **Target repo only.** All implementation work happens in `C:\src\ElBruno.LLMProxies`; `C:\src\ElBruno.CopilotHarness` stays read-only during delivery phases.
2. **Route by primary concern.** If a task spans UI and API, route by the dominant risk area, then pull in reviewers as needed.
3. **Phase gates are hard gates.** Link validates build/test/runtime expectations before Morpheus marks a PRD phase complete.
4. **Scribe records durable decisions.** Shared decisions go to `.squad/decisions.md`; personal learnings stay in agent histories.
5. **Rai reviews user-facing, security-sensitive, and telemetry-sensitive changes before they ship.**
6. **Ralph keeps the queue moving.** With no remote backlog, Ralph monitors PRD phase work, local diffs, and squad logs for the next action.
