
# Application Layer

## Overview

The Application Layer coordinates business use cases
and defines contracts for external dependencies.

It depends on the Domain Layer and remains independent
of persistence, messaging, and presentation technologies.

The current implementation follows a manual CQRS approach,
separating command operations from query operations.

## Architecture

```mermaid
flowchart TD
    Caller[Caller]

    CH[Command Handlers]
    QH[Query Handlers]

    Domain[Domain Layer]
    WR[IOrderRepository]
    RR[IOrderReadRepository]
    UOW[IUnitOfWork]

    DTO[Read Models / DTOs]

    Caller --> CH
    Caller --> QH

    CH --> Domain
    CH --> WR
    CH --> UOW

    QH --> WR
    QH --> RR
    QH --> DTO
```

## Implemented Use Cases

| Use Case | Type | Status |
|---|---|---|
| CreateOrder | Command | Implemented |
| CancelOrder | Command | Implemented — local cancellation only |
| SubmitOrder | Command | Implemented — dispatch confirmation only |
| ProcessExecution | Command | Implemented |
| GetOrder | Query | Implemented |
| GetOrders | Query | Implemented — filtering, sorting and pagination |

## Command Query Responsibility Segregation

The Application Layer separates operations that modify
business state from operations that retrieve information.

### Commands

Commands represent an intention to modify application state.

Implemented commands:

- CreateOrderCommand
- CancelOrderCommand
- SubmitOrderCommand
- ProcessExecutionCommand

Command handlers coordinate domain operations,
repository access, and persistence.

Business invariants remain the responsibility
of the Domain Layer.

### Queries

Queries retrieve information without modifying
business state.

Implemented queries:

- GetOrderQuery
- GetOrdersQuery

Query handlers return DTOs rather than exposing
domain entities directly to callers.

```mermaid
flowchart LR
    Caller[Caller]

    Caller --> Command
    Caller --> Query

    Command --> CH[Command Handler]
    Query --> QH[Query Handler]

    CH --> Domain[Domain Aggregate]
    Domain --> WR[Write Repository]

    QH --> RR[Read Repository]
    RR --> DTO[Read Model]
```

The current implementation uses manually implemented
handlers without a mediator library.

MediatR integration is planned as a subsequent
refactoring step.

## Create Order Flow

```mermaid
sequenceDiagram
    participant C as Caller
    participant H as CreateOrderHandler
    participant D as Order
    participant R as IOrderRepository
    participant U as IUnitOfWork

    C->>H: CreateOrderCommand
    H->>D: Create()
    D-->>H: Pending Order
    H->>R: AddAsync()
    H->>U: SaveChangesAsync()
    H-->>C: OrderId
```

## Cancel Order Flow

Local cancellation is supported for orders that have
not been submitted to the external trading system.

```mermaid
sequenceDiagram
    participant C as Caller
    participant H as CancelOrderHandler
    participant R as IOrderRepository
    participant D as Order
    participant U as IUnitOfWork

    C->>H: CancelOrderCommand
    H->>R: GetByIdAsync()
    R-->>H: Order

    alt Order not found
        H-->>C: OrderNotFoundException
    else Order is Pending
        H->>D: Cancel()
        H->>U: SaveChangesAsync()
        H-->>C: Success
    else Order is not Pending
        H-->>C: InvalidOperationException
    end
```

### Cancellation Policy

- Pending orders can be cancelled locally.
- Submitted and partially filled orders require
  external cancellation confirmation.
- Terminal orders cannot be cancelled.
- Previously executed quantities are preserved.
- Orders are never deleted as part of cancellation.

### Current Limitations

The current implementation assumes that pending
orders have not been queued for external dispatch.

Future messaging and FIX integration must coordinate
cancellation with order dispatch and handle concurrent
execution reports.

Persistent concurrency control and transactional
guarantees will be introduced in later phases.

## Submit Order Flow

The SubmitOrder use case records the transition
of an order to the Submitted state.

It does not communicate directly with an external
trading venue.

```mermaid
sequenceDiagram
    participant C as Caller
    participant H as SubmitOrderHandler
    participant R as IOrderRepository
    participant D as Order
    participant U as IUnitOfWork

    C->>H: SubmitOrderCommand
    H->>R: GetByIdAsync()
    R-->>H: Order

    alt Order not found
        H-->>C: OrderNotFoundException
    else Order found
        H->>D: MarkSubmitted()
        H->>U: SaveChangesAsync()
        H-->>C: Success
    end
```

### Submission Policy

- Submission must respect domain state transitions.
- Invalid state transitions are rejected.
- Submission state changes are persisted.
- Actual external dispatch is not implemented.
- FIX communication will be introduced later.

## Process Execution Flow

The ProcessExecution use case coordinates the processing
of execution information associated with an existing order.

The Domain Layer remains responsible for validating
execution quantities and maintaining order invariants.

```mermaid
flowchart TD
    A[ProcessExecutionCommand]
    B[ProcessExecutionHandler]
    C[Load Order]
    D[Apply Domain Execution]
    E[Update Order State]
    F[Persist Changes]

    A --> B
    B --> C
    C --> D
    D --> E
    E --> F
```

### Execution Responsibilities

- Retrieve the corresponding order.
- Coordinate execution processing.
- Delegate business rules to the Domain Layer.
- Maintain executed and remaining quantities.
- Maintain execution value and average execution price.
- Persist successful state changes.

External FIX ExecutionReport processing and persistent
execution idempotency will be addressed during
messaging and infrastructure integration.

## Get Order Flow

The GetOrder use case retrieves detailed information
about an individual order.

Domain entities are mapped to application DTOs
before being returned to callers.

```mermaid
sequenceDiagram
    participant C as Caller
    participant H as GetOrderHandler
    participant R as IOrderRepository
    participant M as OrderMapper

    C->>H: GetOrderQuery
    H->>R: GetByIdAsync()
    R-->>H: Order

    alt Order not found
        H-->>C: OrderNotFoundException
    else Order found
        H->>M: Map Order
        M-->>H: OrderDto
        H-->>C: OrderDto
    end
```

## Get Orders Flow

The GetOrders use case retrieves a paginated
collection of lightweight order read models.

Unlike command operations, it does not require
loading complete domain aggregates.

```mermaid
sequenceDiagram
    participant C as Caller
    participant H as GetOrdersHandler
    participant R as IOrderReadRepository

    C->>H: GetOrdersQuery
    H->>H: Validate query
    H->>H: Build OrderSearchCriteria
    H->>R: SearchAsync(criteria)
    R-->>H: PagedResult of OrderSummaryDto
    H-->>C: PagedResult of OrderSummaryDto
```

### Supported Filters

| Filter | Description |
|---|---|
| Symbol | Trading instrument |
| Status | Current order status |
| Side | Buy or Sell |
| Type | Market or Limit |

Multiple filters can be combined in a single query.

### Pagination

Order searches support page-based pagination.

Pagination parameters:

- PageNumber
- PageSize
- Offset

Pagination results include:

- Items
- TotalCount
- PageNumber
- PageSize
- TotalPages
- HasPreviousPage
- HasNextPage

The default query returns the first page
with a page size of 20.

Empty search results are represented by an empty
collection rather than an exception.

### Sorting

Order searches support:

- Ascending sorting.
- Descending sorting.

The current search behavior uses CreatedAt as the
primary sorting field and Id as a secondary field
to provide deterministic ordering.

The default sorting direction is descending.

Concrete database implementations must preserve
the defined search and ordering semantics.

### Query Validation

Invalid pagination parameters and unsupported
enumeration values must be rejected before
repository execution.

Validation is currently performed without
external validation libraries or mediator
pipeline behaviors.

## Read and Write Models

The Application Layer separates domain aggregates
from application read models.

```mermaid
flowchart TD
    A[Order Domain Aggregate]

    A --> B[OrderMapper]
    B --> C[OrderDto]
    B --> D[ExecutionDto]

    R[IOrderReadRepository]
    R --> E[OrderSummaryDto]
    E --> F[PagedResult]
```

### Application DTOs

| DTO | Responsibility |
|---|---|
| OrderDto | Detailed order representation |
| ExecutionDto | Execution information |
| OrderSummaryDto | Lightweight order list representation |

### OrderSummaryDto

The order summary read model contains:

| Property | Description |
|---|---|
| Id | Unique order identifier |
| Symbol | Trading instrument |
| Side | Order direction |
| Type | Order type |
| Status | Current order status |
| Quantity | Original order quantity |
| LimitPrice | Optional limit price |
| FilledQuantity | Executed quantity |
| RemainingQuantity | Unexecuted quantity |
| ActiveQuantity | Quantity still active for execution |
| TotalExecutedValue | Total execution value |
| AverageExecutionPrice | Average execution price |
| IsTerminal | Terminal state indicator |
| CreatedAt | Order creation timestamp |

RemainingQuantity and ActiveQuantity represent
different concepts.

A cancelled order may have a positive remaining
quantity while its active quantity is zero.

### Read Model Principles

- DTOs do not contain domain behavior.
- DTOs do not expose mutable domain aggregates.
- Read models are optimized for application queries.
- Query operations do not modify domain state.
- Read models can be projected directly from
  persistent storage in future implementations.

## Persistence Contracts

The Application Layer defines the following
persistence abstractions.

| Contract | Responsibility |
|---|---|
| IOrderRepository | Domain aggregate retrieval and persistence operations |
| IOrderReadRepository | Filtered, sorted and paginated order searches |
| IUnitOfWork | Persistence coordination |

```mermaid
flowchart TD
    subgraph Application
        CH[Command Handlers]
        QH[Query Handlers]

        WR[IOrderRepository]
        RR[IOrderReadRepository]
        UOW[IUnitOfWork]

        CH --> WR
        CH --> UOW

        QH --> WR
        QH --> RR
    end

    subgraph Infrastructure - Planned
        EF[EF Core]
        DB[(SQL Server)]
        EF --> DB
    end

    EF -. Implements .-> WR
    EF -. Implements .-> RR
    EF -. Implements .-> UOW
```

Concrete implementations will be introduced
in the Infrastructure Layer using EF Core.

The Application Layer does not depend on:

- DbContext
- DbSet
- SQL Server
- Database-specific query implementations
- Messaging infrastructure

Separating read and write contracts does not
require separate physical databases.

A single SQL Server database can support both
contracts during the initial implementation.

## Error Handling

Application handlers propagate errors to callers
when operations cannot be completed successfully.

Current error handling covers:

- Missing orders.
- Invalid application input.
- Invalid domain state transitions.
- Repository failures.
- Operation cancellation.

Unexpected infrastructure exceptions are not
silently ignored.

Centralized HTTP exception handling and error
response mapping will be introduced in the API Layer.

## Cancellation Support

Asynchronous application operations support
CancellationToken propagation.

Cancellation tokens are forwarded to repository
and persistence operations where applicable.

This allows future HTTP requests and background
processing operations to support cooperative
cancellation.

## Testing Strategy

Application unit tests use manually implemented
test doubles instead of concrete infrastructure.

### Test Doubles

| Test Double | Responsibility |
|---|---|
| FakeOrderRepository | In-memory domain aggregate storage |
| FakeOrderReadRepository | In-memory order search operations |
| FakeUnitOfWork | Persistence coordination simulation |

FakeOrderReadRepository supports:

- Filtering.
- Sorting.
- Pagination.
- Search criteria tracking.
- Cancellation token tracking.
- Repository exception simulation.
- Search invocation counting.

### Test Coverage Areas

Application tests verify:

- Successful use case execution.
- Invalid application input.
- Missing orders.
- Invalid domain state transitions.
- Dependency failures.
- Cancellation token propagation.
- Operation ordering.
- DTO mapping and preservation.
- Search criteria propagation.
- Filtering and sorting behavior.
- Pagination and empty search results.

### Application Test Results

| Test Class | Passed |
|---|---:|
| CreateOrderHandlerTests | 12 |
| CancelOrderHandlerTests | 16 |
| SubmitOrderHandlerTests | 16 |
| ProcessExecutionHandlerTests | 27 |
| GetOrderHandlerTests | 16 |
| GetOrdersHandlerTests | 19 |
| **Total** | **106** |

### Solution Test Results

Test execution date: 2026-11-30.

| Test Project | Passed | Failed |
|---|---:|---:|
| TradeFlow.Domain.Tests | 78 | 0 |
| TradeFlow.Application.Tests | 106 | 0 |
| **Total** | **184** | **0** |

Test success rate: 100%.

### Running Tests

Run all solution tests:

```bash
dotnet test
```

Run Application Layer tests:

```bash
dotnet test tests/TradeFlow.Application.Tests
```

Run GetOrdersHandler tests:

```bash
dotnet test --filter FullyQualifiedName~GetOrdersHandlerTests
```

### Testing Limitations

Unit tests do not verify concrete database behavior.

Filtering, sorting, and pagination tests using
FakeOrderReadRepository verify application-level
coordination and simulated repository behavior.

Future integration tests must verify:

- EF Core query translation.
- SQL Server filtering semantics.
- Database ordering and pagination.
- Transaction boundaries.
- Persistent concurrency control.
- Database constraints.
- Persistent execution idempotency.

A 100% test success rate does not imply
100% source code coverage.

## Architecture Decisions

- Use case-oriented application structure.
- Manual CQRS implementation as the initial approach.
- Separate command and query handlers.
- Constructor-based dependency injection.
- Specific repositories instead of generic repositories.
- Separate read and write repository contracts.
- Separate repository and unit of work contracts.
- Domain entities remain responsible for business invariants.
- DTOs isolate callers from domain aggregates.
- Lightweight read models support paginated order lists.
- Query validation occurs before repository execution.
- Asynchronous operations support cooperative cancellation.
- Application unit tests remain independent of infrastructure.
- MediatR integration is planned as a later refactoring.
- Separate physical read and write databases are not required.

## Current Limitations

- No concrete persistence implementation.
- No transactional outbox.
- No FIX order submission.
- No external cancellation confirmation.
- No RabbitMQ or MassTransit integration.
- No authentication or account ownership validation.
- No pre-trade risk validation.
- No database transaction integration tests.
- No persistent concurrency control.
- No persistent request idempotency.
- No persistent execution idempotency guarantees.
- No centralized API exception handling.
- No MediatR pipeline behaviors.
- No measured code coverage baseline.

## Next Steps

### Step 19 — MediatR Integration

- Introduce MediatR.
- Configure dependency injection.
- Migrate existing commands and queries.
- Migrate existing application handlers.
- Introduce pipeline behaviors.
- Evaluate centralized validation.
- Introduce application logging behaviors.
- Preserve existing application behavior.
- Run regression tests.
- Update architecture documentation.

### Subsequent Phases

- Infrastructure Layer implementation.
- EF Core and SQL Server persistence.
- Database migrations.
- Transaction management.
- Optimistic concurrency control.
- Transactional outbox.
- Messaging integration.
- FIX protocol integration.
- ASP.NET Core Web API.
- Integration testing.
- Observability and monitoring.

## Implementation Status

The initial Application Layer implementation
is complete.

All six application use cases are implemented
and covered by unit tests.

The next development phase focuses on MediatR
integration and application pipeline refactoring.
