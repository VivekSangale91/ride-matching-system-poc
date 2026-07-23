# Enterprise Security Guardrails — Latest OWASP Security Protocols (2026 Standard)

This document establishes mandatory security guardrails based on the **Latest OWASP API Security Standard** (incorporating active API Top 10 and 2025/2026 Web Security & Supply Chain additions).

## 1. OWASP API Security Top 10 Protocols (Latest Active Release & 2026 Standard)

### API1:2023/2026 - Broken Object Level Authorization (BOLA)
- Every endpoint accessing or modifying a resource (e.g. `/api/v1/rides/{id}`) MUST verify that the caller is authorized to access that specific `RideId` or `DriverId`.
- Resource ownership validation MUST occur in Application Handlers via Authorization Policy or Security Context.

### API2:2023/2026 - Broken Authentication
- Support API Key & Bearer Token Authentication abstraction.
- All secure endpoints MUST require `[Authorize]`.

### API3:2023/2026 - Broken Object Property Level Authorization (BOPLA)
- Strictly separate incoming Request Models from Domain Entities.
- Do NOT expose or allow binding of internal properties (e.g. `Status`, `MatchedDriverId`) directly from HTTP request body. Use explicit DTO mapping.

### API4:2023/2026 - Unrestricted Resource Consumption & DoS
- Enable .NET 9 `System.Threading.RateLimiting` on all endpoints.
- Enforce Request Body Size Limits (`[RequestSizeLimit(10_000)]`).
- Enforce pagination limits on query APIs (e.g., max 100 items per request).

### API5:2023/2026 - Broken Function Level Authorization
- Enforce Role / Policy requirements (`[Authorize(Policy = "DriverOnly")]`, `[Authorize(Policy = "RiderOnly")]`).

### API6:2023/2026 - Unrestricted Access to Sensitive Business Flows
- Enforce Idempotency Header (`X-Idempotency-Key`) for ride creation & completion to prevent duplicate execution from retries or replay attacks.

### API7:2023/2026 - Server Side Request Forgery (SSRF)
- Strict URL validation and host allow-listing on any outbound requests.

### API8:2023/2026 - Security Misconfiguration & Error Sanitization
- Inject Hardened Security Headers Middleware:
  - `X-Content-Type-Options: nosniff`
  - `X-Frame-Options: DENY`
  - `Content-Security-Policy: default-src 'self'`
  - `Strict-Transport-Security: max-age=31536000; includeSubDomains`
- Disable `X-Powered-By` and server information disclosure headers.
- RFC 7807 `ProblemDetails` global exception handling (no stack traces in non-dev).

### API9:2023/2026 - Improper Inventory Management
- Full OpenAPI / Swagger documentation with explicit versioning (`/api/v1/`).

### API10:2023/2026 - Unsafe Consumption of APIs & Input Sanitization
- Validate all incoming payloads using `FluentValidation` before processing.

## 2. OWASP 2025/2026 Web & Supply Chain Safeguards
- **Software Supply Chain Integrity**: Lock dependencies and verify NuGet package integrity.
- **Mishandling of Exceptional Conditions**: All unhandled async exceptions sanitized into safe ProblemDetails.
- **PII & Data Masking**: Structured loggers MUST redact sensitive customer data (locations/phone numbers).
