# Squad Decisions

## Active Decisions

### 2026-07-12T08:55:56.800-04:00: Initialize Squad v0.10.0 locally in ElBruno.LLMProxies
**By:** Morpheus
**What:** Created the baseline `.squad/` operating structure only in `C:\src\ElBruno.LLMProxies`, with no product code changes, no remote/branch/commit work, and no edits to `C:\src\ElBruno.CopilotHarness`.
**Why:** The PRD and confirmed Init Mode Phase 2 brief require target-repo-only initialization while the source harness stays read-only during delivery phases.
**References:** docs/PRD.md, 83bc54f, .squad/team.md

### 2026-07-12T08:55:56.800-04:00: Lock the confirmed Matrix roster and lowercase agent paths
**By:** Morpheus
**What:** Registered Morpheus, Neo, Trinity, Dozer, Link, Scribe, Ralph, and Rai as the authoritative squad roster, with lowercase agent directories and persistent names preserved exactly as confirmed.
**Why:** The initialization brief explicitly confirmed the Matrix roster and required persistent names to remain stable for future routing, logging, and review work.
**References:** .squad/team.md, .squad/casting/registry.json, .squad/casting/history.json

### 2026-07-12T08:55:56.800-04:00: Use direct local `.squad/` writes until target-bound runtime state is proven safe
**By:** Morpheus
**What:** Seeded decisions, logs, charters, and casting state through direct local file writes instead of runtime `squad_state` mutations.
**Why:** The available `squad_state` tools are not target-path parameterized and may be bound to the parent repository; for this target repo and local state backend, direct local writes are the safe fallback.
**References:** .squad/log/2026-07-12T08-55-56.800-04-00-init-phase-2.md, .squad/orchestration-log/2026-07-12T08-55-56.800-04-00-morpheus.md
