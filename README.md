# Real-Time Ride Matching System (.NET 9 Web API)

A clean, scalable, production-minded backend platform for real-time ride matching, geospatial driver location tracking, and state management built with .NET 9, Clean Architecture, MediatR / CQRS, and OWASP API Security Top 10 Protocols.

## Highlights
- Clean Architecture with domain/application/infrastructure/presentation separation
- REST API with auth, rate limiting, idempotency, and Swagger
- In-memory spatial indexing and background worker for matching
- Unit and integration test suite

## Run
```bash
dotnet test RideMatching.sln
dotnet run --project src/Presentation/RideMatching.Api/RideMatching.Api.csproj
```
