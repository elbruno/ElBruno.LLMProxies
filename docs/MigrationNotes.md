# Migration Notes

## Source repository

Read-only source used for extraction:

- `C:\src\ElBruno.CopilotHarness`

## Migrated projects

- `src/proxies/Proxies.Common` → `src/proxies/Proxies.Common`
- `src/proxies/Proxies.ServiceDefaults` → `src/proxies/Proxies.ServiceDefaults`
- `src/proxies/OllamaProxy` → `src/proxies/OllamaProxy`
- `src/proxies/FoundryProxy` → `src/proxies/FoundryProxy`
- `src/proxies/FoundryLocalProxy` → `src/proxies/FoundryLocalProxy`
- `src/proxies/ProxiesTestApp` → `src/proxies/ProxiesTestApp`
- `src/proxies/AppHost` → `src/AppHost`
- `src/tests/Proxies.Common.Tests` → `tests/Proxies.Common.Tests`
- `src/harness/ElBruno.CopilotHarness.Analytics.Web` → `src/analytics/Analytics.Web`
- `src/tests/ElBruno.CopilotHarness.Analytics.Web.Tests` → `tests/Analytics.Web.Tests`

## New standalone extraction

- `src/analytics/Analytics.Api` (new)
- `tests/Analytics.Api.Tests` (new)

## Key decoupling changes

- Analytics endpoints moved from `/admin/telemetry/usage/*` to `/usage/*`.
- `Analytics.Web` now targets `Analytics.Api` directly.
- `Analytics.Api` has independent SQLite initialization and retention settings.
- Weekly Azure Retail price refresh is hosted in `Analytics.Api` and preserves manual overrides (`IsOverride` precedence).
- `FoundryLocalProxy` package is pinned to `Microsoft.AI.Foundry.Local` **1.2.3**.
