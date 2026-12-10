# ai-assist-api-azure

Thin ASP.NET Core 8 portfolio project: a small AI assist API that demonstrates practical AI integration patterns without becoming the "hero project."

## What this includes
- `POST /api/assist` endpoint for prompt -> assist response
- `IAiClient` abstraction with:
  - `MockAiClient` (default, no key required)
  - `AzureOpenAiClient` (activated only when Azure config is present)
- Built-in .NET rate limiting, partitioned per client IP (`20 req/min` + queue)
- Request body limit 16 KB (Kestrel + middleware + action attribute) → `413` problem details
- Input validation (`Prompt` required, 3-2000 chars)
- RFC 7807 problem details, `X-Correlation-ID` propagation, baseline security headers, non-root container
- Health endpoints:
  - `GET /health` (liveness) and `GET /ready` (readiness) — portfolio-wide probe convention
  - `GET /api/health`, `GET /health/live`, `GET /health/ready` — kept for existing callers
- Unit tests for controller/service behavior using mock clients
- Dockerfile and GitHub Actions CI
- Safety guidance in `docs/SAFETY.md`

## Architecture

```mermaid
flowchart LR
    subgraph Edge[Trust boundary: public HTTP]
        Client([client])
    end
    subgraph Host[Trust boundary: API host]
        Guard[Body limit 16 KB<br/>rate limit per IP<br/>validation]
        Ctrl[AssistController]
        Svc[AssistService]
        Port{{IAiClient}}
        Mock[MockAiClient<br/>default]
        Guard --> Ctrl --> Svc --> Port
        Port --> Mock
    end
    subgraph Azure[Trust boundary: Azure OpenAI - untrusted output]
        AOAI[(Azure OpenAI deployment)]
    end
    Client --> Guard
    Port -->|only when fully configured| AOAI
```

- **Lab:** mock provider by default; no persistence of prompts or responses; API key via config/env only.
- **Production would add:** Entra ID auth and per-user quotas, managed identity to Azure OpenAI (no API key),
  content-safety filters, prompt/response logging policy with PII redaction, APIM token quotas.
- Threat and limit notes: [`docs/SAFETY.md`](docs/SAFETY.md).

## Run locally (mock mode, no Azure key)
1. Install .NET 8 SDK.
2. From repo root:
   - `dotnet restore AiAssistApiAzure.sln`
   - `dotnet run --project AiAssist.Api/AiAssist.Api.csproj`
3. Call:
   - `POST http://localhost:5000/api/assist`
   - body: `{ "prompt": "Help me design a retry strategy for transient cloud failures." }`

## Optional Azure OpenAI configuration
Set placeholders in `AiAssist.Api/appsettings.json` or user-secrets/environment variables:

```json
"AzureOpenAI": {
  "Endpoint": "https://<your-resource>.openai.azure.com",
  "ApiKey": "<your-key>",
  "DeploymentName": "<your-deployment>",
  "ApiVersion": "2024-02-15-preview"
}
```

If any required value is missing, the app automatically stays on `MockAiClient`.

## Cost warning
- Do not commit keys.
- Keep token limits/rate limits enabled.
- Use mock mode for local development unless Azure validation is needed.

## Portfolio map

This repo is one of ten **portfolio labs for senior cloud / platform roles** (.NET 8, Azure, platform engineering).
Each lab is deliberately scoped and lists its limits; none claims to be a production system.

| Pack | Repo | Focus |
|---|---|---|
| Cloud engineering | [azure-orders-microservice](https://github.com/smarudya/azure-orders-microservice) | Orders API, transactional outbox, Service Bus, problem details |
| Cloud engineering | [dotnet-aci-k8s-lab](https://github.com/smarudya/dotnet-aci-k8s-lab) | Hardened container, Kubernetes probes, HPA, PDB, network policy |
| Cloud engineering | [iac-azure-bicep-terraform](https://github.com/smarudya/iac-azure-bicep-terraform) | Bicep + Terraform, naming and cost-tag conventions, mock-provider tests |
| Cloud engineering | [cloud-observability-demo](https://github.com/smarudya/cloud-observability-demo) | OpenTelemetry, KQL, SLIs/SLOs, burn-rate alerts, incident runbook |
| Cloud engineering | [ai-assist-api-azure](https://github.com/smarudya/ai-assist-api-azure) | Azure OpenAI assist API, per-client rate limits, request size limits |
| Institutional | [entra-oidc-secure-api](https://github.com/smarudya/entra-oidc-secure-api) | Entra ID / OIDC resource server, exact-scope policies, JWKS |
| Institutional | [multi-tenant-saas-dotnet](https://github.com/smarudya/multi-tenant-saas-dotnet) | Tenant isolation, per-tenant quotas and rate limits |
| Institutional | [event-payments-saga](https://github.com/smarudya/event-payments-saga) | Idempotent payments, saga + compensation, outbox, audit |
| Institutional | [gdpr-data-residency-lab](https://github.com/smarudya/gdpr-data-residency-lab) | Fail-closed data residency, PII log redaction |
| Institutional | [platform-golden-path](https://github.com/smarudya/platform-golden-path) | Service template, shared HTTP baseline (ADR-0002), CODEOWNERS |

Every ASP.NET Core API in the portfolio follows the same HTTP baseline: `X-Correlation-ID`, security headers,
RFC 7807 problem details and `/health` + `/ready` probes
([ADR-0002](https://github.com/smarudya/platform-golden-path/blob/main/docs/adr/0002-service-baseline.md)).
