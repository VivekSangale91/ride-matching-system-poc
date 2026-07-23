# Real-Time Ride Matching System (.NET 9 Web API)

A clean, scalable, production-minded backend platform for real-time ride matching, geospatial driver location tracking, and state management built with **.NET 9**, **Clean Architecture**, **MediatR / CQRS**, and **OWASP API Security Top 10 Protocols**.

---

## 🏛️ Architecture Overview

The system strictly follows **Clean Architecture** principles, enforcing separation of concerns and testability:

```
d:\Projects\POC\Assignment\
├── src\
│   ├── Core\
│   │   ├── RideMatching.Domain\          # Entities, Value Objects, Domain Events, Enums, Exceptions
│   │   └── RideMatching.Application\     # CQRS Commands/Queries, DTOs, FluentValidation, Interfaces
│   ├── Infrastructure\
│   │   └── RideMatching.Infrastructure\  # EF Core SQLite DbContext, Spatial Index, Background Worker, Engine
│   └── Presentation\
│       └── RideMatching.Api\             # REST Controllers, Security Middleware, Bearer Auth, Swagger
├── tests\
│   ├── RideMatching.UnitTests\           # xUnit Unit Test Suite & NetArchTest Guardrails (72 tests)
│   └── RideMatching.IntegrationTests\    # WebApplicationFactory E2E Integration Test Suite (4 tests)
├── Postman\
│   └── RideMatchingSystem.postman_collection.json
├── .agent\rules\                         # Agentic Governance Rules & Standards
├── IMPLEMENTATION_PLAN.md                # Enterprise Solution Architecture Blueprint
└── README.md
```

---

## 🔒 Security Protocols & OWASP API Security Top 10 Mitigations

| OWASP Risk | Mitigation Strategy | Implementation | Status |
| :--- | :--- | :--- | :--- |
| **API1: BOLA** | Resource Ownership verification in Controllers & Domain logic (`ClaimsPrincipal` user check). | `Api/Controllers/*` | ✅ Implemented |
| **API2: Broken Auth** | `ApiKeyAuthenticationHandler` supporting `Bearer driver-{guid}` and `Bearer rider-{guid}`. | `Api/Authentication/ApiKeyAuthenticationHandler.cs` | ✅ Implemented |
| **API3: BOPLA** | Strict separation of DTOs from Domain Entities to prevent Mass Assignment. | `Application/DTOs/*` | ✅ Implemented |
| **API4: Resource Consumption** | .NET 9 `System.Threading.RateLimiting` & `[RequestSizeLimit]` middleware. | `Api/Program.cs` | ✅ Implemented |
| **API5: Broken Function Auth** | Policy Authorization (`[Authorize(Policy = "DriverOnly")]`, `[Authorize(Policy = "RiderOnly")]`). | `Api/Controllers/*` | ✅ Implemented |
| **API6: Sensitive Business Flows** | `IdempotencyMiddleware` catching state-mutating requests (`X-Idempotency-Key`). | `Api/Middleware/IdempotencyMiddleware.cs` | ✅ Implemented |
| **API7: SSRF** | Coordinate bounds validation (-90..+90, -180..+180) and URL sanitization. | `Application/Validators/*` | ✅ Implemented |
| **API8: Security Misconfiguration** | Security Headers (`X-Frame-Options`, `CSP`, `HSTS`, `nosniff`) & RFC 7807 Exception Sanitization. | `Api/Middleware/Middlewares.cs` | ✅ Implemented |
| **API9: Inventory Management** | OpenAPI / Swagger specification with XML comments and schema examples. | `Api/Program.cs` & Swashbuckle | ✅ Implemented |
| **API10: Unsafe API Consumption** | Comprehensive payload validation pipeline via `FluentValidation`. | `Application/Common/Behaviors/ValidationBehavior.cs` | ✅ Implemented |

---

## ⚡ Concurrency & Real-Time Driver Matching

1. **Sub-Millisecond Geospatial Search**: High-performance thread-safe `InMemorySpatialIndexService` using the **Haversine formula** to filter candidate drivers within radius $R$.
2. **Atomic Driver Lock**: `SemaphoreSlim` mutex locking per driver ID guarantees that concurrent ride requests can **never double-assign the same driver**.
3. **Decoupled Asynchronous Processing**: If no online driver is immediately available inline, the request is queued in a `System.Threading.Channels` pipeline and picked up by `RideMatchingBackgroundWorker` for automated background retry.
4. **Post-Commit Domain Events**: Domain events (`DriverMatchedEvent`, `RideRequestedEvent`) are dispatched via MediatR *after* database transactions commit successfully.
5. **Optimistic Locking**: `IsConcurrencyToken()` configured on EF Core entities to protect against concurrent update races.

---

## 🛠️ Setup & Run Instructions

### Prerequisites
- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)

### 1. Run Complete Test Suite (Unit + Integration)
```bash
dotnet test RideMatching.sln
```
> **Pass Rate**: 76/76 tests passing (72 Unit + 4 Integration).

### 2. Launch API Server
```bash
dotnet run --project src/Presentation/RideMatching.Api/RideMatching.Api.csproj
```
The server will start at `http://localhost:5000`.

### 3. Check System Health
Open your browser or curl:
👉 **`http://localhost:5000/health`** (Returns `Healthy` 200 OK)

### 4. Interactive Swagger UI
Open browser to:
👉 **[http://localhost:5000/swagger](http://localhost:5000/swagger)**

All endpoints support `Bearer` Authentication (`Bearer driver-{guid}` or `Bearer rider-{guid}`).

### 5. Automated Postman E2E Testing
1. Import `Postman/RideMatchingSystem.postman_collection.json` into Postman.
2. Execute requests sequentially:
   - **Register Driver** (Auto-extracts `driverId` and `driverAuth` token)
   - **Update Driver Location**
   - **Driver Go Online**
   - **Register Rider** (Auto-extracts `riderId` and `riderAuth` token)
   - **Create Ride Request** (Idempotency Key header attached & auto-matched!)
   - **Get Ride Status**
   - **Driver Accept Ride**
   - **Driver Complete Ride**
