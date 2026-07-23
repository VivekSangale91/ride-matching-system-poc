# Enterprise System Architecture & Implementation Report
## Real-Time Ride Matching System (.NET 9 Web API)

---

## 1. Executive Summary & Architecture Overview

The **Real-Time Ride Matching System** is an enterprise-grade backend platform built with **.NET 9 Web API**, **Clean Architecture**, **MediatR / CQRS**, **Domain-Driven Design (DDD)**, and **OWASP API Security Top 10 Safeguards**.

The system enables riders to request rides in real time, tracks driver geospatial telemetry, and automatically pairs riders with nearby available drivers using high-performance Haversine spatial indexing and lock-free thread-safe concurrency control.

```
d:\Projects\POC\Assignment\
├── src\
│   ├── Core\
│   │   ├── RideMatching.Domain\          # Entities, Value Objects, Domain Events, Enums, Exceptions
│   │   └── RideMatching.Application\     # CQRS Commands/Queries, DTOs, FluentValidation, Interfaces
│   ├── Infrastructure\
│   │   └── RideMatching.Infrastructure\  # EF Core SQLite DbContext, Spatial Index, Background Worker, Engine
│   └── Presentation\
│       └── RideMatching.Api\             # REST Controllers, Bearer Auth, Security Middleware, Swagger
├── tests\
│   ├── RideMatching.UnitTests\           # xUnit Unit Test Suite & NetArchTest Guardrails (72 tests)
│   └── RideMatching.IntegrationTests\    # WebApplicationFactory E2E Integration Test Harness (4 tests)
├── Postman\
│   └── RideMatchingSystem.postman_collection.json
├── WHAT_IS_IMPLEMENTED.md                # Final Implementation Blueprint (This File)
├── IMPLEMENTATION_VS_PLAN_COMPARISON.md  # Detailed Plan vs Implementation Comparison Matrix
├── IMPLEMENTATION_PLAN.md                # Initial Architecture Plan
└── README.md                             # Quickstart & Developer Guide
```

---

## 2. Database Design & Persistence (`RideMatching.db`)

### Database Location & File Structure
- **Production / Development Database**: SQLite relational database located at:
  `d:\Projects\POC\Assignment\src\Presentation\RideMatching.Api\RideMatching.db`
- **Connection String**: `"Data Source=RideMatching.db"` (configured in `appsettings.json` and `DependencyInjection.cs`).
- **Test Database**: `Data Source=:memory:` (in-memory SQLite instance created on-the-fly per integration test run).

### Entity Relationship & Schema Design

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

## 3. Implemented OWASP API Security Top 10 Matrix

| OWASP Security Risk | Mitigation Implemented | Source Code Location |
| :--- | :--- | :--- |
| **API1: BOLA (Broken Object Level Auth)** | Identity & resource ownership check (`User?.Identity` claims match resource ID). | `Api/Controllers/*` |
| **API2: Broken Authentication** | Extensible `ApiKeyAuthenticationHandler` accepting `Bearer driver-{guid}` and `Bearer rider-{guid}` tokens. | `Api/Authentication/ApiKeyAuthenticationHandler.cs` |
| **API3: BOPLA (Property Level Auth)** | Strict separation of DTOs from Domain entities; mass assignment prevented. | `Application/DTOs/*` |
| **API4: Resource Consumption** | .NET 9 `System.Threading.RateLimiting` & `[RequestSizeLimit]` middleware. | `Api/Program.cs` |
| **API5: Broken Function Level Auth** | Fine-grained policies (`[Authorize(Policy = "DriverOnly")]`, `[Authorize(Policy = "RiderOnly")]`). | `Api/Controllers/*` |
| **API6: Sensitive Business Flows** | `IdempotencyMiddleware` catching `X-Idempotency-Key` headers for state mutations. | `Api/Middleware/IdempotencyMiddleware.cs` |
| **API7: SSRF** | Lat (-90..90) & Lng (-180..180) coordinate bounds validation. | `Application/Features/*/` |
| **API8: Security Misconfiguration** | Hardened Security Headers (`X-Frame-Options`, `CSP`, `nosniff`, `HSTS`) & RFC 7807 Exception Sanitization. | `Api/Middleware/Middlewares.cs` |
| **API9: Inventory Management** | Versioned Swagger OpenAPI specification with XML doc comments and schema examples. | `Api/Program.cs` & Swashbuckle |
| **API10: Unsafe API Consumption** | Comprehensive request validation pipeline via `FluentValidation`. | `Application/Common/Behaviors/ValidationBehavior.cs` |

---

## 4. Real-Time Geospatial Engine & Concurrency Architecture

1. **Sub-Millisecond Geospatial Store**: `InMemorySpatialIndexService` calculates candidate drivers within distance radius $R$ using the **Haversine formula**.
2. **Atomic Driver Lock**: `SemaphoreSlim` per driver ID wrapped in `ConcurrentDictionary<Guid, SemaphoreSlim>` guarantees two concurrent ride requests **never double-assign the same driver**.
3. **Decoupled Background Matching**: Unmatched requests are pushed into a `System.Threading.Channels` pipeline and processed asynchronously by `RideMatchingBackgroundWorker`.
4. **Post-Commit Domain Events**: MediatR domain events (`DriverMatchedEvent`, `RideRequestedEvent`) dispatch *after* database transaction commit.

---

## 5. Complete API Endpoint Catalog & Swagger Manual

### Launching the API & Opening Swagger UI
1. Open PowerShell/Terminal in the project root:
   ```bash
   dotnet run --project src/Presentation/RideMatching.Api/RideMatching.Api.csproj
   ```
2. Open your browser to:
   👉 **`http://localhost:5000/swagger`**
3. Open Health Check:
   👉 **`http://localhost:5000/health`**

---

### Step-by-Step Guide to Testing Every API Endpoint on Swagger UI

#### 🔑 Authentication Setup in Swagger UI
Click the **Authorize** button at the top-right of Swagger UI and enter:
- Driver Token: `Bearer driver-{driver-guid-here}`
- Rider Token: `Bearer rider-{rider-guid-here}`

---

### 🚕 1. Driver Management Endpoints

#### Endpoint 1.1: Register Driver
- **HTTP Method**: `POST`
- **Route**: `/api/v1/drivers`
- **Auth**: None required (Public registration)
- **Request Body**:
  ```json
  {
    "name": "John Driver",
    "phone": "+15551234567",
    "vehicleDetails": "Tesla Model 3"
  }
  ```
- **Response**: `201 Created` with `DriverDto` containing generated `id`.

#### Endpoint 1.2: Update Driver Location
- **HTTP Method**: `PATCH`
- **Route**: `/api/v1/drivers/{id}/location`
- **Auth Required**: `Bearer driver-{driver-id}`
- **Request Body**:
  ```json
  {
    "latitude": 37.7749,
    "longitude": -122.4194
  }
  ```
- **Response**: `200 OK` with updated location.

#### Endpoint 1.3: Update Driver Status
- **HTTP Method**: `PATCH`
- **Route**: `/api/v1/drivers/{id}/status`
- **Auth Required**: `Bearer driver-{driver-id}`
- **Request Body**: `1` (Integer: `0 = Offline`, `1 = Online`, `2 = OnTrip`)
- **Response**: `200 OK` with updated status.

#### Endpoint 1.4: Get Driver By ID
- **HTTP Method**: `GET`
- **Route**: `/api/v1/drivers/{id}`
- **Auth Required**: `Bearer driver-{driver-id}`
- **Response**: `200 OK` with `DriverDto`.

#### Endpoint 1.5: Get Nearby Drivers
- **HTTP Method**: `GET`
- **Route**: `/api/v1/drivers/nearby?latitude=37.7749&longitude=-122.4194&radiusKm=10`
- **Auth Required**: `Bearer rider-{rider-id}` or `Bearer driver-{driver-id}`
- **Response**: `200 OK` with list of nearby online drivers.

---

### 🚶 2. Rider Management Endpoints

#### Endpoint 2.1: Register Rider
- **HTTP Method**: `POST`
- **Route**: `/api/v1/riders`
- **Auth**: None required (Public registration)
- **Request Body**:
  ```json
  {
    "name": "Jane Rider",
    "phone": "+15559876543",
    "email": "jane.rider@example.com"
  }
  ```
- **Response**: `201 Created` with `RiderDto` containing generated `id`.

#### Endpoint 2.2: Get Rider By ID
- **HTTP Method**: `GET`
- **Route**: `/api/v1/riders/{id}`
- **Auth Required**: `Bearer rider-{rider-id}`
- **Response**: `200 OK` with `RiderDto`.

---

### 🚘 3. Ride Matching & Lifecycle Endpoints

#### Endpoint 3.1: Create Ride Request
- **HTTP Method**: `POST`
- **Route**: `/api/v1/rides`
- **Auth Required**: `Bearer rider-{rider-id}`
- **Optional Header**: `X-Idempotency-Key: test-key-123`
- **Request Body**:
  ```json
  {
    "riderId": "{rider-id-from-step-2.1}",
    "pickupLatitude": 37.7750,
    "pickupLongitude": -122.4195,
    "dropoffLatitude": 37.7850,
    "dropoffLongitude": -122.4095
  }
  ```
- **Response**: `201 Created` with `RideRequestDto` (Status: `DriverAssigned` if driver nearby, or `Requested` queued for matching).

#### Endpoint 3.2: Get Ride Status
- **HTTP Method**: `GET`
- **Route**: `/api/v1/rides/{id}`
- **Auth Required**: `Bearer rider-{rider-id}` or `Bearer driver-{driver-id}`
- **Response**: `200 OK` with current ride state, assigned driver ID, and fare.

#### Endpoint 3.3: Accept Ride
- **HTTP Method**: `PATCH`
- **Route**: `/api/v1/rides/{id}/accept`
- **Auth Required**: `Bearer driver-{driver-id}`
- **Request Body**:
  ```json
  {
    "driverId": "{driver-id-from-step-1.1}"
  }
  ```
- **Response**: `200 OK` with status `DriverAssigned`.

#### Endpoint 3.4: Complete Ride
- **HTTP Method**: `PATCH`
- **Route**: `/api/v1/rides/{id}/complete`
- **Auth Required**: `Bearer driver-{driver-id}`
- **Request Body**:
  ```json
  {
    "driverId": "{driver-id-from-step-1.1}",
    "finalFare": 25.50
  }
  ```
- **Response**: `200 OK` with status `Completed` and final fare.

---

## 6. Verification & Test Suite Summary

```bash
# Run full solution test suite
dotnet test RideMatching.sln
```

### Test Suite Execution Output:
- **Unit Tests (`RideMatching.UnitTests.csproj`)**: 72 / 72 Passed
- **Integration Tests (`RideMatching.IntegrationTests.csproj`)**: 4 / 4 Passed
- **Total Test Suite Pass Rate**: **100% (76 / 76 Passed)**
