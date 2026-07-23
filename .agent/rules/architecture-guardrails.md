# Clean Architecture Guardrails & Testing Policies

## 1. Architectural Dependency Matrix
- `RideMatching.Domain` -> Depend on NOTHING.
- `RideMatching.Application` -> Depend ONLY on `RideMatching.Domain`.
- `RideMatching.Infrastructure` -> Depend on `RideMatching.Application` & `RideMatching.Domain`.
- `RideMatching.Api` -> Depend on `RideMatching.Infrastructure`, `RideMatching.Application`, & `RideMatching.Domain`.

## 2. Architecture Enforcement Tests (`NetArchTest`)
The project suite includes automated architecture tests verifying:
- Domain project has no reference to Microsoft.EntityFrameworkCore or ASP.NET Core.
- Controllers do not reference EF Core `DbContext` directly.
- CQRS Commands and Queries are immutable records.
- All Handlers implement `IRequestHandler<TRequest, TResponse>`.

## 3. Testing Guardrails (100% Target Coverage)
- Unit tests MUST cover:
  1. Domain entities & state machine transitions.
  2. Value Objects validation & methods.
  3. Spatial Index insertion, update, removal, and distance queries.
  4. Matching Engine driver candidate selection & atomic concurrency locking.
  5. Application Handlers & FluentValidation rules.
  6. API Controllers & Exception Middleware.
  7. NetArchTest Architecture Guardrails.
