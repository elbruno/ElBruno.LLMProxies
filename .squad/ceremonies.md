# Ceremonies

> Standard squad checkpoints for ElBruno.LLMProxies delivery.

## Design Review

| Field | Value |
|-------|-------|
| **Trigger** | auto |
| **When** | before |
| **Condition** | 2+ agents touch the same subsystem or a task changes contracts between proxies, analytics, or AppHost |
| **Facilitator** | Morpheus |
| **Participants** | all-relevant |
| **Time budget** | focused |
| **Enabled** | ✅ yes |

**Agenda:**
1. Review the PRD requirement and phase scope.
2. Agree on contracts, ports, and cross-project boundaries.
3. Identify read-only source references versus target repo changes.
4. Assign implementation, validation, and review ownership.

---

## Phase Gate Review

| Field | Value |
|-------|-------|
| **Trigger** | auto |
| **When** | after |
| **Condition** | A task claims a PRD phase deliverable or completion gate |
| **Facilitator** | Morpheus |
| **Participants** | Morpheus, Link, Rai, all-involved |
| **Time budget** | focused |
| **Enabled** | ✅ yes |

**Agenda:**
1. Verify deliverables against `docs/PRD.md`.
2. Confirm targeted build/test/runtime validation evidence.
3. Check docs and disclaimer requirements.
4. Record ship/no-ship decision in `.squad/decisions.md`.

---

## Pre-Ship RAI Review

| Field | Value |
|-------|-------|
| **Trigger** | auto |
| **When** | before |
| **Condition** | User-facing UI/content changes, telemetry/persistence changes, or any security-sensitive change |
| **Facilitator** | Rai |
| **Participants** | Rai + author + reviewer |
| **Time budget** | focused |
| **Enabled** | ✅ yes |

**Agenda:**
1. Scan for secrets, injection risks, and privacy leaks.
2. Verify analytics does not capture prompt text or unnecessary PII.
3. Verify required disclaimers remain visible on cost surfaces.
4. Log the verdict to `.squad/rai/audit-trail.md`.

---

## Retrospective

| Field | Value |
|-------|-------|
| **Trigger** | auto |
| **When** | after |
| **Condition** | build failure, test failure, reviewer rejection, or missed PRD gate |
| **Facilitator** | Morpheus |
| **Participants** | all-involved |
| **Time budget** | focused |
| **Enabled** | ✅ yes |

**Agenda:**
1. What happened? (facts only)
2. Root cause analysis.
3. What changes before the next pass?
4. Record action items and ownership.

---

## Retrospective with Enforcement

| Field | Value |
|-------|-------|
| **Trigger** | auto |
| **When** | weekly |
| **Condition** | No retrospective log in `.squad/log/` within the last 7 days while active delivery work exists |
| **Facilitator** | Morpheus |
| **Participants** | all |
| **Time budget** | focused |
| **Enabled** | yes |
| **Enforcement skill** | retro-enforcement |

**Agenda:**
1. What shipped this week?
2. What stayed blocked and why?
3. Which PRD risks changed?
4. What is the next concrete action per owner?
