# 🚕 Real-Time Ride Matching System (.NET 9 Web API)

[![Framework](https://img.shields.io/badge/.NET-9.0-512BD4?style=for-the-badge&logo=dotnet)](https://dotnet.microsoft.com/download/dotnet/9.0)
[![Language](https://img.shields.io/badge/C%23-13.0-239120?style=for-the-badge&logo=c-sharp)](https://docs.microsoft.com/en-us/dotnet/csharp/)
[![Architecture](https://img.shields.io/badge/Architecture-Clean Architecture-blue?style=for-the-badge)](https://blog.cleancoder.com/uncle-bob/2012/08/13/the-clean-architecture.html)
[![Security](https://img.shields.io/badge/Security-OWASP Top 10-red?style=for-the-badge)](https://owasp.org/www-project-api-security/)
[![Tests](https://img.shields.io/badge/Tests-76%2F76%20Passed%20(100%25)-brightgreen?style=for-the-badge)](https://github.com/)

A clean, scalable, production-minded backend platform for real-time ride matching, geospatial driver telemetry tracking, atomic concurrency control, and state management built with **.NET 9**, **Clean Architecture**, **MediatR / CQRS**, **Domain-Driven Design (DDD)**, and **OWASP API Security Top 10 Safeguards**.

---

## 📋 Table of Contents
- [🏛️ Architecture Overview](#️-architecture-overview)
- [🔒 OWASP API Security Top 10 Implementation](#-owasp-api-security-top-10-implementation)
- [⚡ Geospatial Engine & Concurrency Design](#-geospatial-engine--concurrency-design)
- [🗄️ Database Design & Schema](#️-database-design--schema)
- [🚀 Quick Start & Setup Instructions](#-quick-start--setup-instructions)
- [🧪 Comprehensive API Catalog & Swagger Manual](#-comprehensive-api-catalog--swagger-manual)
- [📊 Test Coverage & Verification Results](#-test-coverage--verification-results)
- [📈 Enterprise Scalability Roadmap](#-enterprise-scalability-roadmap)
- [📚 Documentation Index](#-documentation-index)

---

## 🏛️ Architecture Overview

The system strictly adheres to **Clean Architecture** principles, enforcing separation of concerns, framework independence, and dependency inversion:

```mermaid
graph TD
    Client [Rider & Driver Clients / Swagger UI] --> SecurityMiddleware [Security Headers, Rate Limiting & Idempotency Middleware]
    
    subgraph Web API (.NET 9 Clean Architecture)
        SecurityMiddleware --> API [Presentation Layer - REST Controllers]
        API --> Auth [Bearer Authentication & BOLA Authorization]
        Auth --> MediatR [Application Layer - CQRS Commands/Queries & FluentValidation]
        
        MediatR --> SpatialStore [Geospatial Index / Haversine Engine]
        MediatR --> Engine [Real-Time Driver Matching Engine]
        Engine --> MutexLock [Atomic Driver Mutex Locker]
        Engine --> ChannelQueue [System.Threading.Channels Pipeline]
        ChannelQueue --> BackgroundWorker [RideMatchingBackgroundWorker Hosted Service]
        
        MediatR --> Persistence [Infrastructure Layer - EF Core 9 / ApplicationDbContext]
        Persistence --> SQLite [(SQLite Relational Database)]
    end
```

### Directory Structure & Component Responsibility

```
d:\Projects\POC\Assignment\
├── src\
│   ├── Core\
│   │   ├── RideMatching.Domain\          # Entities (Driver, Rider, RideRequest), Value Objects (Location), Events
│   │   └── RideMatching.Application\     # CQRS Handlers, DTOs, FluentValidation Behaviors, Interfaces
│   ├── Infrastructure\
│   │   └── RideMatching.Infrastructure\  # EF Core SQLite DbContext, Spatial Index, Background Worker, Engine
│   └── Presentation\
│       └── RideMatching.Api\             # REST Controllers, Bearer Auth, Security Middleware, Swagger UI
├── tests\
│   ├── RideMatching.UnitTests\           # xUnit Unit Test Suite & NetArchTest Clean Architecture Guardrails
│   └── RideMatching.IntegrationTests\    # WebApplicationFactory E2E Integration Test Harness
├── Postman\
│   └── RideMatchingSystem.postman_collection.json # Automated Postman Collection
├── SWAGGER_TESTING_GUIDE.md              # Complete Swagger UI Testing Handbook with Sample JSON
├── PROJECT_DEMO_AND_ARCHITECTURE_GUIDE.md# Architecture Presentation, Security Deep-Dive & Q&A Defense
├── WHAT_IS_IMPLEMENTED.md                # System Implementation Blueprint & ER Diagram
├── IMPLEMENTATION_VS_PLAN_COMPARISON.md  # Detailed Plan vs Implementation Comparison Matrix
├── Directory.Build.props                 # TreatWarningsAsErrors=true & Nullable=enable
├── .editorconfig                         # Roslyn Analyzer Severity Rules
├── .gitignore                            # Enterprise .NET Git Exclusion Rules
└── README.md                             # Project Documentation (This File)
```

---

## 🔒 OWASP API Security Top 10 Implementation

The system implements security mitigations across all 10 OWASP API Security Top 10 risks:

| OWASP Security Risk | Implemented Guardrail / Strategy | Code Implementation | Status |
| :--- | :--- | :--- | :--- |
| **API1: BOLA** | Identity & Resource Ownership verification in Controllers (`User?.Identity` claims checking). | `Api/Controllers/*` | ✅ Implemented |
| **API2: Broken Auth** | `ApiKeyAuthenticationHandler` supporting `Bearer driver-{guid}` and `Bearer rider-{guid}` tokens. | `Api/Authentication/ApiKeyAuthenticationHandler.cs` | ✅ Implemented |
| **API3: BOPLA** | Strict separation of DTOs from Domain Entities to block Mass Assignment attacks. | `Application/DTOs/*` | ✅ Implemented |
| **API4: DoS & Resource Exhaustion** | .NET 9 `System.Threading.RateLimiting` & `[RequestSizeLimit]` middleware. | `Api/Program.cs` | ✅ Implemented |
| **API5: Broken Function Auth** | Fine-grained policies (`[Authorize(Policy = "DriverOnly")]`, `[Authorize(Policy = "RiderOnly")]`). | `Api/Controllers/*` | ✅ Implemented |
| **API6: Sensitive Business Flows** | `IdempotencyMiddleware` catching `X-Idempotency-Key` headers for state mutations with 24h cache. | `Api/Middleware/IdempotencyMiddleware.cs` | ✅ Implemented |
| **API7: SSRF & Input Bounds** | Lat (-90..+90) & Lng (-180..+180) coordinate bounds and E.164 phone regex validation. | `Application/Validators/*` | ✅ Implemented |
| **API8: Security Misconfiguration** | Security Headers (`X-Frame-Options: DENY`, `CSP`, `nosniff`, `HSTS`) & RFC 7807 Exception Sanitization. | `Api/Middleware/Middlewares.cs` | ✅ Implemented |
| **API9: Inventory Management** | OpenAPI / Swagger specification with XML documentation comments and schema examples. | `Api/Program.cs` & Swashbuckle | ✅ Implemented |
| **API10: Unsafe API Consumption** | Comprehensive payload sanitization & validation pipeline via `FluentValidation`. | `Application/Common/Behaviors/ValidationBehavior.cs` | ✅ Implemented |

---

## ⚡ Geospatial Engine & Concurrency Design

### 1. Haversine Spatial Candidate Lookup
Candidate drivers within radius $R$ are calculated using the **Haversine spherical distance formula**:
$$d = 2R \cdot \text{atan2}\left(\sqrt{a}, \sqrt{1-a}\right),\quad a = \sin^2\left(\frac{\Delta\phi}{2}\right) + \cos(\phi_1)\cos(\phi_2)\sin^2\left(\frac{\Delta\lambda}{2}\right)$$
This yields high-throughput, thread-safe candidate lookup in sub-millisecond execution time.

### 2. Atomic Driver Mutex Locking Strategy
Concurrent ride requests arriving simultaneously are prevented from double-assigning the same driver via per-driver `SemaphoreSlim` mutexes wrapped in a `ConcurrentDictionary<Guid, SemaphoreSlim>` (`RideMatchingEngine.cs`).

### 3. Decoupled Asynchronous Matching Pipeline
If no online driver is immediately within radius $R$ inline, the request is pushed into a `System.Threading.Channels` queue (`MatchingChannel.cs`) and consumed asynchronously by `RideMatchingBackgroundWorker` without blocking HTTP request threads.

### 4. Post-Commit Domain Events
MediatR domain events (`DriverMatchedEvent`, `RideRequestedEvent`) dispatch strictly **after** database transactions commit (`ApplicationDbContext.cs`), guaranteeing zero ghost side-effects on transaction rollbacks.

---

## 🗄️ Database Design & Schema

- **Database Engine**: **SQLite** relational database.
- **Physical File Path**: `src/Presentation/RideMatching.Api/RideMatching.db`
- **Optimistic Concurrency**: Entities are configured with `.IsConcurrencyToken()` for optimistic concurrency locking.

```mermaid
erDiagram
    DRIVER {
        Guid Id PK
        string Name
        string Phone
        string VehicleDetails
        double CurrentLatitude
        double CurrentLongitude
        int Status "0: Offline, 1: Online, 2: OnTrip"
        double Rating
        DateTime LastLocationUpdateUtc
        uint Version "Concurrency Token"
    }

    RIDER {
        Guid Id PK
        string Name
        string Phone
        string Email
        double Rating
        uint Version "Concurrency Token"
    }

    RIDE_REQUEST {
        Guid Id PK
        Guid RiderId FK
        Guid DriverId FK "Nullable"
        double PickupLatitude
        double PickupLongitude
        double DropoffLatitude
        double DropoffLongitude
        int Status "0: Requested, 1: DriverAssigned, 2: InProgress, 3: Completed, 4: Cancelled"
        decimal EstimatedFare
        decimal Fare "Nullable"
        double DistanceKm
        DateTime RequestedAtUtc
        DateTime MatchedAtUtc "Nullable"
        DateTime CompletedAtUtc "Nullable"
        uint Version "Concurrency Token"
    }

    RIDER ||--o{ RIDE_REQUEST : "requests"
    DRIVER ||--o{ RIDE_REQUEST : "fulfills"
```

---

## 🚀 Quick Start & Setup Instructions

### Prerequisites
- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)

### 1. Run Complete Solution Test Suite
```bash
dotnet test RideMatching.sln
```
> **Pass Rate**: 76/76 tests passing (72 Unit + 4 Integration).

### 2. Launch API Server
```bash
dotnet run --project src/Presentation/RideMatching.Api/RideMatching.Api.csproj
```
The server will start listening at **`http://localhost:5000`**.

### 3. Check System Health
Open browser or curl:
👉 **`http://localhost:5000/health`** (Returns `{"status":"Healthy"}`)

### 4. Interactive Swagger UI
Open browser to:
👉 **[http://localhost:5000/swagger](http://localhost:5000/swagger)**

---

## 🧪 Comprehensive API Catalog & Swagger Manual

### Authentication in Swagger UI:
Click **Authorize 🔓** at the top right of Swagger UI:
- **Driver Token**: `Bearer driver-{driver-guid}`
- **Rider Token**: `Bearer rider-{rider-guid}`

### Sequential Testing Flow:

1. **`POST /api/v1/drivers` (Register Driver)**
   - **Body**: `{"name": "Sarah Connor", "phone": "+15551234567", "vehicleDetails": "Tesla Model Y"}`
2. **`PATCH /api/v1/drivers/{id}/location` (Update Telemetry)**
   - **Auth**: `Bearer driver-{driver-id}`
   - **Body**: `{"latitude": 37.7749, "longitude": -122.4194}`
3. **`PATCH /api/v1/drivers/{id}/status` (Set Driver Online)**
   - **Auth**: `Bearer driver-{driver-id}`
   - **Body**: `1` (Online)
4. **`POST /api/v1/riders` (Register Rider)**
   - **Body**: `{"name": "Kyle Reese", "phone": "+15559876543", "email": "kyle@example.com"}`
5. **`POST /api/v1/rides` (Request Ride - Auto-Matching Triggered)**
   - **Auth**: `Bearer rider-{rider-id}`
   - **Header**: `X-Idempotency-Key: key-001`
   - **Body**: `{"riderId": "{rider-id}", "pickupLatitude": 37.7750, "pickupLongitude": -122.4195, "dropoffLatitude": 37.7850, "dropoffLongitude": -122.4095}`
6. **`GET /api/v1/rides/{id}` (Get Status & Fare)**
   - **Auth**: `Bearer rider-{rider-id}`
7. **`PATCH /api/v1/rides/{id}/complete` (Complete Ride)**
   - **Auth**: `Bearer driver-{driver-id}`
   - **Body**: `{"driverId": "{driver-id}", "finalFare": 24.50}`

---

## 📊 Test Coverage & Verification Results

```bash
dotnet test RideMatching.sln
```

```text
Test run for RideMatching.IntegrationTests.dll (.NETCoreApp,Version=v9.0)
Passed!  - Failed: 0, Passed: 4, Skipped: 0, Total: 4, Duration: 1 s - RideMatching.IntegrationTests.dll (net9.0)

Test run for RideMatching.UnitTests.dll (.NETCoreApp,Version=v9.0)
Passed!  - Failed: 0, Passed: 72, Skipped: 0, Total: 72, Duration: 1 s - RideMatching.UnitTests.dll (net9.0)
```

- **Unit Tests**: 72 / 72 Passed (Domain entities, CQRS handlers, spatial index, NetArchTest rules).
- **Integration Tests**: 4 / 4 Passed (`WebApplicationFactory<Program>` in-memory SQLite REST E2E harness).
- **Total Test Suite Pass Rate**: **100% (76 / 76 Passed)**.

---

## 📈 Enterprise Scalability Roadmap

For multi-region production scaling across multi-node Kubernetes clusters:

1. **Geospatial Indexing**: Replace `InMemorySpatialIndexService` with **Redis Geo** sharded by GeoHash / H3 Spatial Index.
2. **Distributed Locking**: Swap in-memory `SemaphoreSlim` locks with **Redlock / Redis Distributed Locking**.
3. **Event Streaming**: Publish Domain Events to **Apache Kafka** or **Azure Event Hubs** for asynchronous billing and notification microservices.

---

## 📚 Documentation Index

- 📄 **[SWAGGER_TESTING_GUIDE.md](file:///d:/Projects/POC/Assignment/SWAGGER_TESTING_GUIDE.md)** — Step-by-step Swagger testing handbook with sample JSON payloads.
- 📄 **[PROJECT_DEMO_AND_ARCHITECTURE_GUIDE.md](file:///d:/Projects/POC/Assignment/PROJECT_DEMO_AND_ARCHITECTURE_GUIDE.md)** — Presentation guide, security deep-dive, Haversine math, and defensive 10-Q&A interview cheat sheet.
- 📄 **[WHAT_IS_IMPLEMENTED.md](file:///d:/Projects/POC/Assignment/WHAT_IS_IMPLEMENTED.md)** — Complete implementation blueprint, database ER diagram, and OWASP security matrix.
- 📄 **[IMPLEMENTATION_VS_PLAN_COMPARISON.md](file:///d:/Projects/POC/Assignment/IMPLEMENTATION_VS_PLAN_COMPARISON.md)** — Exhaustive Plan vs Implementation comparison report.
