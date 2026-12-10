# Safety Notes

## PII handling
- Do not send personal, customer, or regulated data in prompts.
- This sample does not persist prompts/responses; add retention controls before production use.

## Prompt injection awareness
- Treat LLM output as untrusted.
- Never execute returned code or commands automatically.
- Add downstream allow-lists and human review for high-impact actions.

## Cost controls
- Mock provider is the default to avoid accidental spend.
- Azure requests use low `max_tokens` and conservative temperature.
- Keep rate limits enabled and monitor token usage in Azure metrics.

## Abuse and resource limits (defence in depth)

| Layer | Control | Response |
|---|---|---|
| Kestrel | `MaxRequestBodySize` = 16 KB (also bounds chunked bodies) | 413 |
| Middleware | `RequestBodyLimitMiddleware` rejects declared `Content-Length` > 16 KB before model binding | 413 `application/problem+json` |
| Action | `[RequestSizeLimit(16 KB)]` on `POST /api/assist` | 413 |
| Validation | `Prompt` required, 3–2000 chars | 400 validation problem |
| Rate limit | fixed window **per client IP**: 20 req/min + queue of 5 | 429 |

16 KB covers the 2000-char prompt at worst-case 4-byte UTF-8 plus JSON envelope; anything larger is rejected
before it can reach the model and incur token cost.

Behind a reverse proxy, the client IP comes from `X-Forwarded-For` only after `UseForwardedHeaders` is configured
with known proxies; without that, all callers share the proxy's partition. Production would also add per-identity
(Entra ID `oid`) limits and an Azure API Management token quota.

## Traceability
- Every response carries `X-Correlation-ID`; the id is in the log scope so a user report maps to server logs
  without logging the prompt itself.
