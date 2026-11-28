
# Application Layer

## Overview

The Application Layer coordinates business use cases
and defines contracts for external dependencies.

It depends on the Domain Layer and remains independent
of persistence and messaging technologies.

## Architecture

```mermaid
flowchart TD
    Caller[Caller]
    Handler[Application Handler]
    Domain[Domain Layer]
    Repository[IOrderRepository]
    UOW[IUnitOfWork]

    Caller --> Handler
    Handler --> Domain
    Handler --> Repository
    Handler --> UOW
```

## Implemented Use Cases

| Use Case | Type | Status |
|---|---|---|
| CreateOrder | Command | Implemented |
| CancelOrder | Command | Planned |
| SubmitOrder | Command | Planned |
| ProcessExecution | Command | Planned |
| GetOrder | Query | Planned |
| GetOrders | Query | Planned |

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

## Persistence Contracts

- IOrderRepository
- IUnitOfWork

The concrete implementations will be introduced
in the Infrastructure Layer using EF Core.

## Testing Strategy

Application unit tests use manually implemented
test doubles:

- FakeOrderRepository
- FakeUnitOfWork

The tests verify successful execution, validation,
dependency failures, cancellation token propagation,
and operation ordering.

## Architecture Decisions

- Use case-oriented application structure.
- Manual CQRS implementation as the initial approach.
- Constructor-based dependency injection.
- Specific repositories instead of generic repositories.
- Separate repository and unit of work contracts.
- Domain entities remain responsible for business invariants.
- MediatR integration is planned as a later refactoring.

## Current Limitations

- No concrete persistence implementation.
- No transactional outbox.
- No FIX order submission.
- No authentication or account ownership validation.
- No pre-trade risk validation.
- No database transaction integration tests.
- No persistent request idempotency.

## Next Steps

Implement additional commands and queries,
followed by MediatR integration and pipeline behaviors.
