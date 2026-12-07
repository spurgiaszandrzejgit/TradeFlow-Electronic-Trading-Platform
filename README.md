# TradeFlow — Electronic Trading Platform

![.NET](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet)
![Status](https://img.shields.io/badge/Status-In%20Development-yellow)

TradeFlow is a production-inspired electronic trading platform and independent software engineering portfolio project. It explores order management, trade execution, financial consistency, and reliable distributed communication using .NET and FIX 4.4.

**Current status:** Domain modeling and six application use cases are implemented, including MediatR dispatch, centralized validation, structured logging, and application pipeline tests. Database persistence, external trading connectivity, and the trading terminal are planned. The solution is not yet a runnable trading system.

## Core capabilities

| Capability | Status |
|---|---|
| Order creation, local cancellation and submission confirmation | Implemented |
| Partial and full execution processing | Implemented |
| Order lifecycle and financial invariants | Implemented |
| In-memory aggregate execution deduplication | Implemented |
| Order details, filtering, sorting and pagination | Implemented |
| Centralized request validation and logging | Implemented |
| SQL Server persistence and concurrency control | Planned |
| FIX gateway and exchange simulator | Planned |
| Reliable messaging, portfolio and live trading terminal | Planned |

## Technology stack

| Area | Implemented | Planned |
|---|---|---|
| Backend | C#, .NET 10 | ASP.NET Core |
| Architecture | Clean Architecture, DDD, CQRS, MediatR | Transactional Outbox |
| Validation | FluentValidation | API error mapping |
| Persistence | Repository and Unit of Work contracts | EF Core, SQL Server, Redis, MongoDB |
| Trading | Domain execution model | FIX 4.4, QuickFIX/n |
| Messaging | — | RabbitMQ, MassTransit |
| Frontend | — | Angular, SignalR |
| Observability | ILogger structured logging | Serilog, OpenTelemetry |
| Testing | xUnit, Coverlet collector | Database, API and messaging integration tests |
| Delivery | — | Docker Compose, GitHub Actions |

## Architecture

The solution separates business rules from application orchestration and infrastructure. Dependencies point inward; the Domain Layer has no dependency on persistence, MediatR or logging.

```mermaid
flowchart TD
    API[REST API / Consumers - planned] -.-> APP[Application Layer]
    APP --> DOM[Domain Layer]
    APP --> PORTS[Persistence Contracts]
    INF[Infrastructure - planned] -. implements .-> PORTS
    INF -.-> DOM
    INF -.-> DB[(SQL Server - planned)]
```

### Application pipeline

```mermaid
flowchart LR
    C[Caller] --> S[ISender]
    S --> L[LoggingBehavior]
    L --> V[ValidationBehavior]
    V --> H[Request Handler]
    H --> D[Domain / Persistence Contracts]
```

Commands coordinate state changes; queries return DTOs. The pipeline centralizes request validation, execution timing and logging while preserving cancellation and exception propagation.

### Target system

```mermaid
flowchart LR
    UI[Angular Terminal] --> API[ASP.NET Core API]
    API --> DB[(SQL Server)]
    API --> MQ[RabbitMQ / MassTransit]
    MQ --> FIX[FIX Gateway]
    FIX <-->|FIX 4.4| EX[Exchange Simulator]
    FIX --> MQ
    API -->|SignalR| UI
```

This diagram describes the intended MVP, not deployed services. Reliable publication and transaction boundaries will be designed during persistence and messaging integration.

## Domain model

`Order` is the aggregate root and owns its `Execution` collection. The domain enforces valid state transitions, quantity limits, limit-price protection and execution consistency. Monetary calculations use `decimal`.

Submission currently records a state transition; it does not send an order to a trading venue. Cancellation is local and restricted to pending orders at the application level.

See [Domain documentation](docs/domain/order-aggregate.md) for lifecycle diagrams, invariants and financial calculations.

## Project structure

```text
src/
  TradeFlow.Domain/
  TradeFlow.Application/
    Abstractions/Persistence/
    Common/Behaviors/
    Orders/Commands/
    Orders/Queries/
    Orders/DTOs/
    Orders/Mapping/
    DependencyInjection.cs
tests/
  TradeFlow.Domain.Tests/
  TradeFlow.Application.Tests/
    Common/Behaviors/
    Fakes/
    Integration/
    Orders/Validators/
docs/
  domain/
  application/
  adr/
TradeFlow.slnx
global.json
```

## Testing

At `e681a56`, the Release build passed with warnings treated as errors. All 322 tests passed (78 Domain and 244 Application), with no skipped tests.

| Test category | Cases |
|---|---:|
| Domain unit tests | 78 |
| Application handler tests | 103 |
| Request validator tests | 59 |
| Pipeline behavior unit tests | 26 |
| Application pipeline integration tests | 29 |
| Pagination model tests | 27 |
| **Total** | **322** |

Application integration tests use real MediatR and dependency injection with fake persistence and logging. They verify dispatch, validation, execution order, cancellation and exception propagation. They do not establish database transaction guarantees or distributed reliability.

## Getting started

Prerequisites: .NET 10 SDK (see `global.json`) and Git. No database or message broker is required for the current test suite.

```bash
git clone https://github.com/spurgiaszandrzejgit/TradeFlow-Electronic-Trading-Platform.git
cd TradeFlow-Electronic-Trading-Platform
dotnet restore TradeFlow.slnx
dotnet build TradeFlow.slnx -c Release -warnaserror
dotnet test TradeFlow.slnx -c Release --no-build
```

Optional coverage and dependency audit:

```bash
dotnet test TradeFlow.slnx --collect:"XPlat Code Coverage"
dotnet list TradeFlow.slnx package --vulnerable --include-transitive
```

## Development roadmap

| Phase | Status |
|---|---|
| Domain modeling and unit tests | Implemented |
| Application use cases, MediatR pipeline and verification (Steps 15–20) | Complete |
| Infrastructure project setup for EF Core and SQL Server (Step 21) | Next |
| SQL persistence, concurrency control and transactional outbox | Planned |
| ASP.NET Core API | Planned |
| FIX gateway and exchange simulator | Planned |
| RabbitMQ and MassTransit | Planned |
| Portfolio and additional storage | Planned |
| Angular trading terminal | Planned |
| Docker, CI/CD and observability | Planned |

## Documentation

- [Domain Layer](docs/domain/order-aggregate.md) — aggregate, lifecycle and business rules.
- [Application Layer](docs/application/application-layer.md) — use cases, pipeline, contracts and testing decisions.
- [ADR 0001](docs/adr/0001-request-pipeline.md) — request dispatch and behavior order.
- [ADR 0002](docs/adr/0002-persistence-boundary.md) — persistence contracts and save boundaries.

## Scope

TradeFlow is an educational, production-inspired system, not a live brokerage or high-frequency trading platform. Advanced risk engines, market data infrastructure, regulatory reporting and multi-venue routing are outside the current MVP.
