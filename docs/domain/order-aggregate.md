# Domain Layer — Order Aggregate

## Overview

The Domain Layer contains TradeFlow's core trading rules. It is implemented in C# on .NET 10 and has no dependencies on persistence, messaging, FIX, MediatR, or presentation frameworks.

The model follows Domain-Driven Design (DDD): business behavior belongs to domain entities, while the Application Layer coordinates use cases and Infrastructure provides external integrations.

## Aggregate Model

`Order` is the aggregate root. `Execution` represents an individual fill. All execution-related changes to an order pass through the aggregate root, protecting consistency between its lifecycle, quantities, and execution history.

```mermaid
classDiagram
    class Order {
        +Guid Id
        +string Symbol
        +OrderSide Side
        +OrderType Type
        +OrderStatus Status
        +decimal Quantity
        +decimal? LimitPrice
        +decimal FilledQuantity
        +decimal RemainingQuantity
        +decimal ActiveQuantity
        +decimal TotalExecutedValue
        +decimal? AverageExecutionPrice
        +Create() Order
        +MarkSubmitted()
        +ApplyExecution(Execution execution)
        +Cancel()
        +Reject()
    }
    class Execution {
        +Guid Id
        +Guid OrderId
        +string ExternalExecutionId
        +decimal Quantity
        +decimal Price
        +decimal NotionalValue
        +DateTimeOffset ExecutedAt
        +Create() Execution
    }
    Order "1" *-- "0..*" Execution : contains
```

### Design Principles

- Rich domain model with explicit business operations.
- Private constructors and static factory methods prevent invalid initial states.
- Private setters and a read-only execution collection protect aggregate state.
- Computed financial properties avoid unnecessary duplicated values.
- Decimal arithmetic and UTC timestamps provide consistent financial and temporal representations.

## Order Types and Validation

| Type | Rule |
|---|---|
| Market | No limit price is allowed. |
| Buy Limit | Positive limit price; execution price must not exceed it. |
| Sell Limit | Positive limit price; execution price must not be below it. |

Order creation requires a non-empty symbol, valid side and type, and positive quantity. Symbols are normalized. New orders start in `Pending` with no executions.

Execution creation requires a non-empty order identifier and external execution identifier, positive quantity and price, and a valid non-default timestamp.

## Order Lifecycle

```mermaid
stateDiagram-v2
    [*] --> Pending
    Pending --> Submitted : Submit
    Pending --> Cancelled : Cancel
    Pending --> Rejected : Reject
    Submitted --> PartiallyFilled : Partial fill
    Submitted --> Filled : Full fill
    Submitted --> Cancelled : Cancel
    Submitted --> Rejected : Reject
    PartiallyFilled --> PartiallyFilled : Additional fill
    PartiallyFilled --> Filled : Final fill
    PartiallyFilled --> Cancelled : Cancel remainder
    Filled --> [*]
    Cancelled --> [*]
    Rejected --> [*]
```

`Filled`, `Cancelled`, and `Rejected` are terminal states. They cannot accept new executions or transition to another state. Identical previously processed executions may still be replayed without changing the aggregate.

The domain supports cancellation of pending, submitted, and partially filled orders. The current Application Layer permits local cancellation only for pending orders; external cancellation coordination remains planned.

## Execution Processing

`Order.ApplyExecution()` validates an execution before modifying aggregate state.

```mermaid
flowchart TD
    A[Incoming execution] --> B{Valid order ownership?}
    B -->|No| X[Reject operation]
    B -->|Yes| C{External ID already exists?}
    C -->|Yes| D{Identical data?}
    D -->|Yes| N[Return without changes]
    D -->|No| X
    C -->|No| E{Valid status, quantity and price?}
    E -->|No| X
    E -->|Yes| F[Record execution and update filled quantity]
    F --> G{Fully executed?}
    G -->|Yes| H[Filled]
    G -->|No| I[PartiallyFilled]
```

Key invariants:

- Executions must belong to the order.
- New fills require `Submitted` or `PartiallyFilled` status.
- Executed quantity cannot exceed the remaining quantity.
- Limit price restrictions must be respected.
- Identical duplicates do not change state; conflicting duplicates are rejected.
- Failed business validation must not modify the aggregate.

### Idempotency

Duplicate detection uses `ExternalExecutionId` within an individual order. Replays with the same quantity, price, and timestamp are ignored; conflicting data raises an exception.

This is domain-level duplicate detection, not a persistent exactly-once guarantee. Database uniqueness, concurrency control, and transactional consistency remain infrastructure responsibilities.

## Financial Calculations

All quantities, prices, and monetary calculations use `decimal`. Average execution price is quantity-weighted and is `null` before the first fill.

| Calculation | Formula |
|---|---|
| Notional value | Execution quantity × price |
| Total executed value | Sum of execution notional values |
| Average execution price | Total executed value / filled quantity |
| Remaining quantity | Original quantity − filled quantity |
| Active quantity | Remaining quantity for non-terminal orders; otherwise zero |

Example: a market order for 100 shares receives three fills.

| Fill | Quantity | Price | Notional value |
|---|---:|---:|---:|
| EXEC-001 | 40 | 150.00 | 6,000.00 |
| EXEC-002 | 30 | 151.00 | 4,530.00 |
| EXEC-003 | 30 | 152.00 | 4,560.00 |
| Total | 100 | — | 15,090.00 |

The final average execution price is **150.90** and the order becomes `Filled`.

If the order is cancelled after only the first fill, its filled quantity remains 40, remaining quantity remains 60, and active quantity becomes zero. Cancellation never reverses completed executions. Active quantity describes local lifecycle state, not confirmed external venue activity.

Database precision and scale, instrument tick sizes, lot sizes, and rounding policies must be defined separately.

## Error Handling

The domain uses standard .NET argument exceptions for invalid input and `InvalidOperationException` for invalid state transitions or conflicting executions. Exceptions propagate through the Application Layer; HTTP and messaging error mapping belong to their respective boundaries.

## Testing

`TradeFlow.Domain.Tests` uses xUnit without external infrastructure. The established Domain Layer baseline is 78 unit test cases.

Coverage areas include order and execution creation, lifecycle transitions, partial and full fills, overfill protection, limit prices, cancellation, rejection, duplicate and conflicting executions, encapsulation, and financial precision.

```bash
dotnet test tests/TradeFlow.Domain.Tests
```

A passing test suite does not establish database guarantees or a measured code coverage percentage.

## Current Scope and Limitations

The core order aggregate and its application use cases are implemented. The following capabilities remain outside the current domain implementation:

- Order amendments, pending cancellation, trade corrections, and late execution reconciliation.
- Multiple venues, time-in-force, portfolio management, and pre-trade risk.
- Currency conversion, fees, and instrument-specific precision rules.
- Persistent deduplication, optimistic concurrency, and transactional outbox.

External FIX messages will be translated at the integration boundary rather than introduced into the domain model.

## Related Documentation

- [Project overview](../../README.md)
- [Application Layer](../application/application-layer.md)
