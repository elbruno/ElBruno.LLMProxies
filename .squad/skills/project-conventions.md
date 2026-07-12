---
name: "project-conventions"
description: "Core delivery rules for ElBruno.LLMProxies"
domain: "orchestration"
confidence: "high"
source: "manual"
---

## Context
Use this skill for any work in `ElBruno.LLMProxies` so the team stays aligned with the PRD and extraction boundaries.

## Patterns
- Work only in `C:\src\ElBruno.LLMProxies`; `C:\src\ElBruno.CopilotHarness` remains read-only until the final extraction cleanup phase.
- Do not add `ElBruno.CopilotHarness.*` project references. If logic is needed, extract or recreate it inside this repo.
- Fixed ports from the PRD are part of the contract: OllamaProxy 5099, FoundryProxy 5100, FoundryLocalProxy 5101, Analytics.Web 5103; Analytics.Api port remains an open decision.
- Analytics must never persist prompt or user message text. Token usage and cost estimation only.
- Any UI surface showing USD estimates must carry the planning-only disclaimer from the PRD.
- A PRD phase is not done until code, docs, and targeted validation all pass.

## Examples
- Good: migrate `Analytics.Web` into `src/analytics/Analytics.Web` with `TelemetryApi:BaseUrl` config and no harness project references.
- Bad: pointing new code back at Router.Api internals or copying secrets/config defaults into committed files.

## Anti-Patterns
- Editing source files in `ElBruno.CopilotHarness` during delivery phases.
- Treating partial tests or missing docs as “close enough” for a phase gate.
- Sending prompt text, emails, or other unnecessary personal data into analytics storage or logs.
