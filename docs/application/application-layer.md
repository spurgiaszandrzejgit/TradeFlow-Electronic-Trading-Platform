# Application Layer

The Application Layer coordinates trading use cases and defines contracts for external dependencies. It depends on the Domain Layer but not on EF Core, SQL Server, messaging or presentation implementations.

Steps 15–18 introduced manual CQRS. Step 19 migrated the existing handlers to MediatR and introduced centralized validation, logging and pipeline integration tests without changing domain ownership of business rules.

Step 20 verified the pipeline and pagination model in Release. See [ADR 0001](../adr/0001-request-pipeline.md) for behavior order and [ADR 0002](../adr/0002-persistence-boundary.md) for save boundaries.

## Architecture

```mermaid
flowchart TD
    C[Caller] --> S[ISender]
    S --> L[LoggingBehavior]
    L --> V[ValidationBehavior]
    V --> CH[Command Handlers]
    V --> QH[Query Handlers]
    CH --> D[Domain Aggregate]
    CH --> WR[IOrderRepository]
    CH --> U[IUnitOfWork]
    QH --> WR
    QH --> RR[IOrderReadRepository]
    QH --> DTO[Application DTOs]
```

MediatR provides in-process request dispatch, not distributed messaging. CQRS separates commands from queries without requiring separate databases or event sourcing.

## Use cases

| Request | Response | Responsibility |
|---|---|---|
| CreateOrderCommand | Guid | Create and save a pending order |
| CancelOrderCommand | None | Cancel a pending order locally |
| SubmitOrderCommand | None | Record submission confirmation |
| ProcessExecutionCommand | None | Apply an execution and persist changes |
| GetOrderQuery | OrderDto | Retrieve detailed order information |
| GetOrdersQuery | PagedResult of OrderSummaryDto | Search orders |

Submission does not dispatch FIX messages. External cancellation confirmation and coordination with queued dispatch remain planned. Duplicate executions are handled by the domain; unchanged aggregates are not saved again by the execution handler.

## Request pipeline

`AddApplication()` registers MediatR handlers and FluentValidation validators from the Application assembly. Open generic behaviors are registered in this order:

```csharp
configuration.AddOpenBehavior(typeof(LoggingBehavior<,>));
configuration.AddOpenBehavior(typeof(ValidationBehavior<,>));
```

Logging wraps validation so rejected requests are logged as well as successful requests. Callers should dispatch requests through `ISender.Send`; invoking handlers directly bypasses the pipeline.

```mermaid
sequenceDiagram
    participant C as Caller
    participant L as LoggingBehavior
    participant V as ValidationBehavior
    participant H as Handler
    C->>L: Send request via ISender
    L->>L: Log start and start timer
    L->>V: Validate request
    alt Invalid request
        V-->>L: ValidationException
        L->>L: Log warning
        L-->>C: Rethrow exception
    else Valid request
        V->>H: Execute handler
        alt Success
            H-->>V: Response
            V-->>L: Response
            L->>L: Log completion and duration
            L-->>C: Response
        else Failure
            H-->>V: Exception
            V-->>L: Exception
            L->>L: Log classified failure
            L-->>C: Rethrow exception
        end
    end
```

The host is responsible for configuring logging providers and persistence implementations. The Application Layer only registers its own services.

## Validation and business rules

Each of the six requests has a FluentValidation validator. `ValidationBehavior` runs validators sequentially, uses an independent validation context for each validator, aggregates failures and throws `ValidationException` before invoking the handler.

| Responsibility | Location |
|---|---|
| Required fields, enum values, positive quantities and prices | Request validators |
| Pagination bounds and offset overflow | GetOrdersQueryValidator |
| Symbol normalization and use case coordination | Handlers / domain creation |
| Order existence and local cancellation policy | Handlers |
| State transitions, overfill protection and execution consistency | Domain |
| Database constraints and concurrency | Future infrastructure |

Domain invariants remain enforced even when requests are constructed outside MediatR. Request validators do not perform database lookups. Sequential validation avoids concurrent access to shared scoped dependencies if asynchronous rules are introduced later.

## Logging and cancellation

`LoggingBehavior` uses `ILogger<T>` and `Stopwatch` for structured logging and elapsed time measurement.

| Outcome | Log level |
|---|---|
| Request started | Debug |
| Successful completion | Information |
| Validation failure or missing order | Warning |
| Requested cancellation | Debug |
| Unexpected exception | Error |

Logs include request type, elapsed milliseconds and, where applicable, validation error count or exception type. Raw request/response payloads, order identifiers and exception details are not logged by this behavior. This reduces exposure of trading data but limits diagnostic detail; host-level observability will require an explicit data protection policy.

Cancellation tokens are forwarded through behaviors, handlers and persistence contracts. Exceptions propagate to callers without automatic retries or conversion to successful responses. Cancellation does not itself guarantee rollback.

## Persistence and read models

| Contract | Responsibility |
|---|---|
| IOrderRepository | Retrieve and add domain aggregates |
| IOrderReadRepository | Filtered, sorted and paginated order searches |
| IUnitOfWork | Coordinate persistence via SaveChangesAsync |

`OrderDto` and `ExecutionDto` expose detailed information without returning mutable domain aggregates. `OrderSummaryDto` supports lightweight order lists.

`GetOrdersQuery` supports Symbol, Status, Side and Type filters. Defaults are page 1, page size 20 and descending order; the maximum page size is 100. Sorting uses CreatedAt and Id as a tie-breaker, as demonstrated by the fake repository. Concrete persistence must preserve these semantics. Blank symbols are treated as no filter; nonblank symbols are trimmed and normalized to uppercase.

`PagedResult<T>` contains items, total count, page metadata and navigation flags. Remaining quantity and active quantity are distinct: a cancelled order can retain an unexecuted quantity while having no active quantity.

## Testing strategy

| Test group | Passed cases | Purpose |
|---|---:|---|
| Handler unit tests | 103 | Use case orchestration and domain interaction |
| Validator unit tests | 59 | Request validation rules |
| LoggingBehavior unit tests | 15 | Logging, timing and data protection |
| ValidationBehavior unit tests | 11 | Aggregation, async validation and cancellation |
| Command pipeline tests | 8 | Command dispatch and validation |
| Query pipeline tests | 6 | Query dispatch and validation |
| Pipeline behavior tests | 5 | Registration and execution order |
| Pipeline resilience tests | 10 | Cancellation and exception propagation |
| PagedResult unit tests | 27 | Constructor guards, read-only snapshots and page navigation |
| **Application total** | **244** | |

At `e681a56`, all 244 Application tests and 78 Domain tests passed in Release. The build completed with zero warnings and zero errors.

`ApplicationTestContext` creates an isolated DI container and scope per test, using real application registrations and fake dependencies (`FakeOrderRepository`, `FakeOrderReadRepository`, `FakeUnitOfWork`, `FakeLogger<T>`). Direct handler tests intentionally bypass the pipeline; integration tests use `ISender`.

```bash
dotnet build TradeFlow.slnx -c Release -warnaserror
dotnet test TradeFlow.slnx -c Release --no-build
dotnet test tests/TradeFlow.Application.Tests/TradeFlow.Application.Tests.csproj --filter "FullyQualifiedName~TradeFlow.Application.Tests.Integration"
```

Fake persistence does not simulate SQL transactions, rollback, EF Core translation or database constraints. These require infrastructure integration tests.

## Architecture decisions and trade-offs

| Decision | Rationale / trade-off |
|---|---|
| MediatR 12.5.0 | In-process dispatch and reusable behaviors; adds a library dependency and indirect execution flow |
| FluentValidation 12.2.0 | Declarative request rules and independent tests; domain invariants still need enforcement |
| Specific repository contracts | Explicit persistence responsibilities without generic repository abstractions |
| ILogger abstraction | Host-independent structured logging; providers are configured later |
| No automatic retry behavior | Avoid unsafe repeated trading operations; reliability requires explicit idempotency and transaction design |

The pinned MediatR version is a learning-project choice. Package maintenance, licensing, compatibility and security should be reassessed before production use. Microsoft.Extensions.Logging.Abstractions and the test DI implementation are currently pinned to 11.0.0; dependency compatibility and vulnerability audit results must be verified locally.

## Current limitations and next steps

The application pipeline is implemented, but concrete persistence, transaction guarantees, persistent idempotency, optimistic concurrency, external order dispatch, authentication, account ownership and risk checks are not yet implemented.

Step 21 starts the Infrastructure project for EF Core and SQL Server. Database integration tests should verify rollback, concurrent updates and duplicate execution handling. Before publishing messages, define how order changes and outbox records will commit together.

[Back to project overview](../../README.md)
