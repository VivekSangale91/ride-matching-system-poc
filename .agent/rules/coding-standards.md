# Enterprise C# & .NET 9 Coding Standards

## 1. General Principles
- Target Framework: `.net9.0`
- Language Features: C# 13 features (Primary constructors, file-scoped namespaces, pattern matching, records for DTOs and value objects, raw string literals).
- Nullability: `#nullable enable` must be enabled across all projects. No suppressed null checks (`!`) without documented invariants.
- Immutability: Prefer `init` properties or record types for DTOs, Commands, Queries, and Value Objects.

## 2. Clean Architecture Rules
- **Domain Layer**: Zero dependencies on EF Core, ASP.NET Core, or third-party infrastructure. Pure C# domain logic.
- **Application Layer**: CQRS Handlers, Interfaces, DTOs, FluentValidation. Depends only on Domain.
- **Infrastructure Layer**: EF Core DB Context, Spatial Indexing, SignalR, External integrations. Implements Application interfaces.
- **Api Layer**: Thin REST Controllers, SignalR Hubs, Middleware, Dependency Injection composition root.

## 3. Asynchronous Programming & Performance
- All IO-bound operations must use `async` / `await` and pass standard `CancellationToken`.
- Do NOT use `.Result` or `.Wait()` under any circumstances to prevent deadlocks.
- Use `ValueTask` for high-frequency hot path methods where synchronous execution is common.

## 4. Error Handling
- Use Domain Exceptions or Result pattern for expected business failures.
- Global Exception Handler converts unhandled exceptions to RFC 7807 `ProblemDetails` responses.
- Stack traces are sanitized in non-development environments.
