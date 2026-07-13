---
marp: true
theme: default
paginate: true
size: 16:9
style: |
  section {
    background: #f8fafc;
    color: #0f172a;
    font-family: "Segoe UI", Arial, sans-serif;
  }
  h1, h2, h3 {
    color: #0b3b78;
  }
  code {
    background: #e2e8f0;
    color: #0f172a;
  }
  strong {
    color: #0b3b78;
  }
---

# ElBruno.LLMProxies
## 5-minute demo (Light Theme)

**OpenAI-compatible BYOK proxies + usage analytics + Aspire orchestration**

---

## 1) Why this repo?

- Teams want **BYOK** control over model endpoints.
- They also need **visibility** into usage and costs.
- `ElBruno.LLMProxies` provides a practical local-first harness for both.

**Message:** Own the request path and measure the outcome.

---

## 2) Architecture at a glance

```mermaid
flowchart LR
  A[VS Code Copilot / Clients] --> B[OpenAI-compatible Proxy]
  B --> C1[OllamaProxy]
  B --> C2[FoundryProxy]
  B --> C3[FoundryLocalProxy]
  B --> D[Analytics.Api]
  D --> E[(SQLite)]
  D --> F[Analytics.Web]
  G[Aspire AppHost] --> B
  G --> D
  G --> F
```

**Message:** Request path, telemetry path, and analytics path are separated and observable.

---

## 3) Quickstart in seconds

```powershell
aspire start --apphost .\src\AppHost\AppHost.csproj --non-interactive
```

Optional full telemetry mode:

```powershell
$env:Parameters__TelemetryMode='full'
aspire start --apphost .\src\AppHost\AppHost.csproj --non-interactive
```

**Show:** services healthy in Aspire dashboard.

---

## 4) BYOK in Copilot

1. Set your Copilot/OpenAI-compatible endpoint to the proxy URL.
2. Use your own key/credentials (BYOK).
3. Keep provider decisions in proxy config, not in client code.

**Show:** Copilot using the proxy endpoint.

**Message:** BYOK stays under your control while preserving a standard API surface.

---

## 5) Live request

- Run one prompt from Copilot (or a compatible client).
- Show the successful response.
- Highlight that the same client flow works while routing through your proxy.

**Message:** No custom client rewrite needed when endpoint is OpenAI-compatible.

---

## 6) Analytics & observability

**Show in Analytics.Web:**
- Request count
- Provider/model usage split
- Price/usage trends

**Message:** Every request becomes a measurable signal for tuning and governance.

---

## 7) Operational value

- Health checks from Aspire/runtime surfaces.
- Fast troubleshooting path via telemetry and service boundaries.
- Safe extension point for adding/changing providers.

**Message:** Better reliability and decision-making, not only request forwarding.

---

## 8) Close (CTA)

**In 3 steps:**
1. Clone and run AppHost
2. Point Copilot/client to the proxy endpoint (BYOK)
3. Review analytics to understand usage and cost

**Final line:** Own the path from prompt to insight.

---

## Presenter timing guide (5:00)

- Slide 1: 0:00–0:20
- Slide 2: 0:20–0:45
- Slide 3: 0:45–1:25
- Slide 4: 1:25–2:15
- Slide 5: 2:15–3:05
- Slide 6: 3:05–3:55
- Slide 7: 3:55–4:30
- Slide 8: 4:30–5:00

