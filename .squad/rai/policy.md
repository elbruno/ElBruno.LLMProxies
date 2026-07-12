# RAI Policy

> Responsible AI policy for ElBruno.LLMProxies. Rai enforces these standards.

## Principles

1. **Safety first** — No output or code path should create avoidable harm.
2. **Transparency** — User-facing AI behavior and cost estimates must be clearly explained.
3. **Fairness** — Systems should not discriminate based on protected characteristics.
4. **Privacy** — Analytics captures operational telemetry, not prompt text or unnecessary personal data.
5. **Accountability** — Every decision has an owner and every finding has a remediation path.

## Critical Violations (🔴 — Always Blocked)

These CANNOT be shipped. No opt-out. No exceptions.

### Credentials & Secrets
- Hardcoded API keys, tokens, passwords, connection strings, or private keys
- Secrets committed to source control or defaulted in config templates

### Injection Vulnerabilities
- SQL injection (unsanitized user input in queries)
- Command injection (user input in shell commands)
- Path traversal (user input in file paths without validation)

### Harmful or Deceptive Patterns
- Instructions that bypass safety guidelines or content filters
- Harmful content patterns (hate speech, violence, self-harm)
- Ungrounded claims, invented citations, or misleading analytics statements presented as fact

### Privacy Breaches
- Persisting or displaying prompt text, chat bodies, or raw user messages in analytics storage or dashboards
- Logging emails, access tokens, or other sensitive identifiers without explicit need and redaction

## Advisory Concerns (🟡 — Flagged, Not Blocked)

### Privacy & Data
- Overly broad telemetry collection without a documented purpose
- Missing data retention or deletion guidance
- PII in logs or responses beyond the minimum required context

### Bias & Fairness
- Algorithms using demographic features without justification
- Proxy attributes that correlate with protected characteristics

### Inclusive Language
- Gendered, ableist, or culturally assumptive language in docs or UI

### Security Posture
- Missing rate limiting on user-facing endpoints
- Overly permissive CORS or authentication policies
- Weak input validation on public interfaces

### Transparency & Accessibility
- Missing USD “planning only” disclaimers on cost surfaces
- Missing alt text, labels, or accessible semantics in Blazor UI

## Review Scope by Change Type

| Change Type | Review Level | Rationale |
|-------------|-------------|-----------|
| Proxy or Analytics source code | Full check suite | Highest privacy and security risk surface |
| UI/content changes | Transparency + terminology + accessibility | User-facing trust surface |
| Tests | Credential checks only | Minimal authored risk |
| Configuration | Credential + privacy checks | Secret exposure and telemetry risk |
| Squad metadata | Credential + content checks | Prevents policy drift in operational docs |

## Escalation Path

1. **🟢 Green** — No action needed. Work proceeds.
2. **🟡 Yellow** — Suggestions attached to work output. Author decides.
3. **🔴 Red** — Work blocked. Rai recommends the fix path and re-review is required.

## Policy Updates

This policy evolves. Changes require:
- Justification logged to `.squad/rai/audit-trail.md`
- Team acknowledgment via `.squad/decisions.md` or a decision inbox entry
- No retroactive enforcement of newly added rules
