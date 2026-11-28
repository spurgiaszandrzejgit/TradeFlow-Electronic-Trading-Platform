# TradeFlow — Domain Layer

## 1. Overview

The Domain Layer represents the core business logic of the TradeFlow Electronic Trading Platform.

It defines trading entities, order lifecycle management, execution processing, financial calculations, and business invariants independently of external infrastructure.

The domain model follows Domain-Driven Design (DDD) principles and is designed to provide a consistent, testable, and maintainable foundation for the trading platform.

### Design Objectives

- Maintain business consistency.
- Protect domain invariants.
- Encapsulate business logic.
- Prevent invalid state transitions.
- Support partial and full order executions.
- Ensure idempotent execution processing.
- Maintain financial calculation precision.
- Remain independent of infrastructure and external protocols.
- Support automated unit testing.

---

## 2. Domain Architecture

The Domain Layer is the innermost layer of the TradeFlow architecture.

```mermaid
flowchart TD
    API[Presentation Layer]
    APP[Application Layer]
    INF[Infrastructure Layer]
    DOM[Domain Layer]

    API --> APP
    APP --> DOM
    INF --> APP
    INF --> DOM

    style DOM fill:#dcfce7,stroke:#16a34a,color:#166534
```

The arrows represent source-code dependency directions.

The Domain Layer does not depend on the Application, Infrastructure, or Presentation layers.

### Infrastructure Independence

The domain model has no direct dependencies on:

- Entity Framework Core
- SQL Server
- RabbitMQ
- MassTransit
- Redis
- MongoDB
- QuickFIX/n
- ASP.NET Core
- Angular

External technologies are integrated through the application and infrastructure boundaries.

---

## 3. Project Structure

```text
TradeFlow/
├── src/
│   └── TradeFlow.Domain/
│       ├── Entities/
│       │   ├── Order.cs
│       │   └── Execution.cs
│       ├── Enums/
│       │   ├── OrderSide.cs
│       │   ├── OrderType.cs
│       │   └── OrderStatus.cs
│       ├── ValueObjects/
│       └── TradeFlow.Domain.csproj
│
├── tests/
│   └── TradeFlow.Domain.Tests/
│       ├── OrderTests.cs
│       ├── ExecutionTests.cs
│       └── TradeFlow.Domain.Tests.csproj
│
└── docs/
    └── domain/
        └── order-aggregate.md
```

### Technology Stack

| Technology | Purpose |
|---|---|
| .NET 10 | Runtime and development platform |
| C# | Domain model implementation |
| xUnit | Automated unit testing |
| Mermaid | Technical architecture diagrams |
| Git | Source control |

---

## 4. Domain-Driven Design

TradeFlow uses a domain-driven approach to represent trading business concepts.

| Concept | Implementation |
|---|---|
| Aggregate Root | Order |
| Entity | Execution |
| Domain Invariants | Validation and business rules |
| Factory Method | Static Create methods |
| Encapsulation | Private setters and collections |
| State Machine | Order lifecycle |
| Idempotency | External execution identifier validation |

### Aggregate Boundary

```mermaid
flowchart LR
    APP[Application Layer]

    subgraph AGG[Order Aggregate]
        ORDER[Order - Aggregate Root]
        E1[Execution 1]
        E2[Execution 2]
        E3[Execution N]

        ORDER --> E1
        ORDER --> E2
        ORDER --> E3
    end

    APP --> ORDER

    style ORDER fill:#dbeafe,stroke:#2563eb,color:#1e40af
    style E1 fill:#dcfce7,stroke:#16a34a,color:#166534
    style E2 fill:#dcfce7,stroke:#16a34a,color:#166534
    style E3 fill:#dcfce7,stroke:#16a34a,color:#166534
```

The Order entity acts as the aggregate root.

All execution-related changes within the aggregate are performed through the Order entity.

This approach protects consistency between the order and its associated executions.

---

## 5. Domain Model

### UML Class Diagram

```mermaid
classDiagram
    direction TB

    class Order {
        +Guid Id
        +string Symbol
        +OrderSide Side
        +OrderType Type
        +decimal Quantity
        +decimal? LimitPrice
        +OrderStatus Status
        +decimal FilledQuantity
        +decimal RemainingQuantity
        +decimal ActiveQuantity
        +decimal TotalExecutedValue
        +decimal? AverageExecutionPrice
        +bool IsTerminal
        +DateTimeOffset CreatedAt
        +IReadOnlyCollection~Execution~ Executions
        -List~Execution~ _executions
        +Create() Order
        +MarkSubmitted() void
        +ApplyExecution(Execution execution) void
        +Cancel() void
        +Reject() void
        -ValidateExecutionPrice(decimal price) void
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

    class OrderSide {
        <<enumeration>>
        Buy
        Sell
    }

    class OrderType {
        <<enumeration>>
        Market
        Limit
    }

    class OrderStatus {
        <<enumeration>>
        Pending
        Submitted
        PartiallyFilled
        Filled
        Cancelled
        Rejected
    }

    Order "1" *-- "0..*" Execution : contains
    Order --> OrderSide
    Order --> OrderType
    Order --> OrderStatus
```

---

## 6. Order Entity

The Order entity represents a request to buy or sell a financial instrument.

It is responsible for managing the order lifecycle, validating executions, maintaining financial consistency, and protecting business invariants.

### Properties

| Property | Type | Description |
|---|---|---|
| Id | Guid | Internal order identifier |
| Symbol | string | Financial instrument symbol |
| Side | OrderSide | Buy or Sell direction |
| Type | OrderType | Market or Limit order |
| Quantity | decimal | Original requested quantity |
| LimitPrice | decimal? | Maximum buy or minimum sell price |
| Status | OrderStatus | Current lifecycle state |
| FilledQuantity | decimal | Cumulative executed quantity |
| RemainingQuantity | decimal | Original quantity minus filled quantity |
| ActiveQuantity | decimal | Unfilled quantity in non-terminal orders |
| TotalExecutedValue | decimal | Total monetary value of executions |
| AverageExecutionPrice | decimal? | Weighted average execution price |
| IsTerminal | bool | Indicates a terminal order state |
| CreatedAt | DateTimeOffset | Order creation timestamp in UTC |
| Executions | IReadOnlyCollection | Associated executions |

### Responsibilities

- Create valid trading orders.
- Normalize financial instrument symbols.
- Manage order state transitions.
- Validate incoming executions.
- Prevent order overfills.
- Protect limit price restrictions.
- Prevent duplicate execution processing.
- Calculate financial values.
- Preserve execution history after cancellation.

---

## 7. Execution Entity

The Execution entity represents an individual fill of a trading order.

A single order may contain multiple executions at different prices and quantities.

### Properties

| Property | Type | Description |
|---|---|---|
| Id | Guid | Internal execution identifier |
| OrderId | Guid | Associated order identifier |
| ExternalExecutionId | string | External trading system execution identifier |
| Quantity | decimal | Quantity executed in this fill |
| Price | decimal | Execution price per unit |
| ExecutedAt | DateTimeOffset | Execution timestamp in UTC |
| NotionalValue | decimal | Quantity multiplied by price |

### Order-to-Execution Relationship

```mermaid
flowchart TD
    O["Order: BUY 100 AAPL"]

    O --> E1["EXEC-001<br/>40 shares at $150"]
    O --> E2["EXEC-002<br/>30 shares at $151"]
    O --> E3["EXEC-003<br/>30 shares at $152"]

    E1 --> R["Filled Quantity: 100<br/>Total Value: $15,090<br/>Average Price: $150.90"]
    E2 --> R
    E3 --> R

    style O fill:#dbeafe,stroke:#2563eb,color:#1e40af
    style R fill:#dcfce7,stroke:#16a34a,color:#166534
```

Executions preserve the individual details of each fill rather than storing only cumulative order values.

---

## 8. Order Types

TradeFlow supports Market and Limit orders.

### Market Order

A Market Order requests execution at available market prices without specifying a limit price.

The final execution price depends on available liquidity and trading venue behavior.

```mermaid
flowchart LR
    O[Market Buy Order]
    O --> L1["40 shares at $150.00"]
    O --> L2["30 shares at $150.10"]
    O --> L3["30 shares at $150.20"]
```

A Market Order must not contain a limit price.

### Limit Order

A Limit Order specifies a price restriction.

- Buy Limit: execution price must not exceed the limit price.
- Sell Limit: execution price must not be below the limit price.

```mermaid
flowchart TD
    O[Limit Order]
    O --> S{Order Side}

    S -->|Buy| B{Execution Price <= Limit Price}
    S -->|Sell| C{Execution Price >= Limit Price}

    B -->|Yes| A[Accept Execution]
    C -->|Yes| A

    B -->|No| R[Reject Domain Operation]
    C -->|No| R

    style A fill:#dcfce7,stroke:#16a34a,color:#166534
    style R fill:#fee2e2,stroke:#dc2626,color:#991b1b
```

### Limit Price Examples

| Order Side | Limit Price | Execution Price | Result |
|---|---:|---:|---|
| Buy | 150.00 | 145.00 | Accepted |
| Buy | 150.00 | 150.00 | Accepted |
| Buy | 150.00 | 155.00 | Invalid |
| Sell | 150.00 | 145.00 | Invalid |
| Sell | 150.00 | 150.00 | Accepted |
| Sell | 150.00 | 155.00 | Accepted |

Invalid external execution reports require separate reconciliation and operational handling.

---

## 9. Order Lifecycle

The Order entity implements a controlled state machine.

### Order States

| State | Description |
|---|---|
| Pending | Order created but not yet marked as submitted |
| Submitted | Order submitted to the trading system |
| PartiallyFilled | Order partially executed |
| Filled | Entire requested quantity executed |
| Cancelled | Remaining active quantity cancelled |
| Rejected | Order rejected before receiving executions |

### State Machine

```mermaid
stateDiagram-v2
    [*] --> Pending

    Pending --> Submitted : Submit
    Pending --> Cancelled : Cancel
    Pending --> Rejected : Reject

    Submitted --> PartiallyFilled : Partial execution
    Submitted --> Filled : Full execution
    Submitted --> Cancelled : Cancel
    Submitted --> Rejected : Reject

    PartiallyFilled --> PartiallyFilled : Additional execution
    PartiallyFilled --> Filled : Final execution
    PartiallyFilled --> Cancelled : Cancel remaining quantity

    Filled --> [*]
    Cancelled --> [*]
    Rejected --> [*]
```

### Allowed State Transitions

| Current State | Allowed Next States |
|---|---|
| Pending | Submitted, Cancelled, Rejected |
| Submitted | PartiallyFilled, Filled, Cancelled, Rejected |
| PartiallyFilled | PartiallyFilled, Filled, Cancelled |
| Filled | None |
| Cancelled | None |
| Rejected | None |

### Terminal States

The following states are terminal:

- Filled
- Cancelled
- Rejected

Terminal orders cannot accept new executions or transition to another state.

Previously processed identical executions may still be replayed without modifying the aggregate.

---

## 10. Execution Processing

The Order aggregate processes individual executions through the ApplyExecution method.

All business validations are performed before the aggregate state is modified.

### Execution Processing Flow

```mermaid
flowchart TD
    START([ApplyExecution])

    START --> NULL{Execution is not null?}
    NULL -->|No| ERROR[Throw Exception]
    NULL -->|Yes| OWNER{OrderId matches?}

    OWNER -->|No| ERROR
    OWNER -->|Yes| DUP{External ID already exists?}

    DUP -->|Yes| SAME{Identical execution data?}
    SAME -->|Yes| IGNORE([Return without changes])
    SAME -->|No| ERROR

    DUP -->|No| STATUS{Valid order status?}

    STATUS -->|No| ERROR
    STATUS -->|Yes| QTY{Quantity within remaining quantity?}

    QTY -->|No| ERROR
    QTY -->|Yes| PRICE{Execution price valid?}

    PRICE -->|No| ERROR
    PRICE -->|Yes| ADD[Add execution to collection]

    ADD --> UPDATE[Update FilledQuantity]
    UPDATE --> FULL{Order fully executed?}

    FULL -->|Yes| FILLED[Set Filled]
    FULL -->|No| PARTIAL[Set PartiallyFilled]

    FILLED --> END([Completed])
    PARTIAL --> END

    style ERROR fill:#fee2e2,stroke:#dc2626,color:#991b1b
    style IGNORE fill:#fef3c7,stroke:#d97706,color:#92400e
    style END fill:#dcfce7,stroke:#16a34a,color:#166534
```

### Processing Guarantees

- Executions must belong to the associated order.
- New executions are accepted only for Submitted or PartiallyFilled orders.
- Executed quantity cannot exceed remaining quantity.
- Execution price must satisfy limit price restrictions.
- Duplicate executions cannot increase filled quantity.
- Failed validation must not modify the aggregate.

---

## 11. Partial and Full Executions

A trading order may be executed through multiple individual fills.

### Example

Original order:

- Symbol: AAPL
- Side: Buy
- Type: Market
- Quantity: 100

```mermaid
sequenceDiagram
    participant S as Trading System
    participant O as Order Aggregate

    Note over O: Submitted - Quantity 100

    S->>O: EXEC-001 - 40 at $150
    Note over O: PartiallyFilled - 40/100

    S->>O: EXEC-002 - 30 at $151
    Note over O: PartiallyFilled - 70/100

    S->>O: EXEC-003 - 30 at $152
    Note over O: Filled - 100/100
```

| Execution | Quantity | Price | Cumulative Quantity | Status |
|---|---:|---:|---:|---|
| Initial | 0 | - | 0 | Submitted |
| EXEC-001 | 40 | 150.00 | 40 | PartiallyFilled |
| EXEC-002 | 30 | 151.00 | 70 | PartiallyFilled |
| EXEC-003 | 30 | 152.00 | 100 | Filled |

---

## 12. Quantity Semantics

TradeFlow distinguishes between original, executed, remaining, and active quantities.

| Property | Meaning |
|---|---|
| Quantity | Original requested quantity |
| FilledQuantity | Cumulative executed quantity |
| RemainingQuantity | Original quantity minus filled quantity |
| ActiveQuantity | Unfilled quantity in non-terminal orders |

### Cancellation Example

```mermaid
flowchart TD
    O["Original Order<br/>100 shares"]

    O --> F["Executed<br/>40 shares"]
    O --> R["Unfilled<br/>60 shares"]

    R --> C["Cancel remaining quantity"]

    F --> FINAL["Cancelled Order<br/>FilledQuantity = 40<br/>RemainingQuantity = 60<br/>ActiveQuantity = 0"]
    C --> FINAL

    style F fill:#dcfce7,stroke:#16a34a,color:#166534
    style C fill:#f1f5f9,stroke:#64748b,color:#334155
```

| Property | Before Cancellation | After Cancellation |
|---|---:|---:|
| Quantity | 100 | 100 |
| FilledQuantity | 40 | 40 |
| RemainingQuantity | 60 | 60 |
| ActiveQuantity | 60 | 0 |
| IsTerminal | false | true |
| Status | PartiallyFilled | Cancelled |

Cancellation does not reverse previously completed executions.

ActiveQuantity represents the local order lifecycle and does not guarantee that the order is currently active at an external trading venue.

---

## 13. Idempotent Execution Processing

Distributed systems may deliver the same message more than once.

For example, an execution message may be processed successfully, but the message acknowledgment may be lost.

TradeFlow protects the aggregate against duplicate execution processing using ExternalExecutionId.

### Duplicate Processing Flow

```mermaid
sequenceDiagram
    participant S as Message Source
    participant O as Order Aggregate

    S->>O: EXEC-001 - 40 at $150
    O->>O: Validate execution
    O->>O: Store execution
    O->>O: FilledQuantity = 40

    Note over S,O: Message is delivered again

    S->>O: EXEC-001 - 40 at $150
    O->>O: Detect existing ExternalExecutionId
    O->>O: Compare execution data
    O-->>S: No state changes

    Note over O: FilledQuantity remains 40
```

### Duplicate Handling Rules

| Scenario | Behavior |
|---|---|
| New external execution identifier | Process execution |
| Same identifier and identical data | Ignore duplicate |
| Same identifier and different quantity | Throw exception |
| Same identifier and different price | Throw exception |
| Same identifier and different timestamp | Throw exception |
| Identical duplicate after full execution | Ignore duplicate |
| Identical duplicate after cancellation | Ignore duplicate |

### Idempotency Scope

Execution identifier uniqueness is currently scoped to an individual order.

The domain model provides in-memory duplicate detection.

Persistent idempotency, database uniqueness constraints, transactional consistency, and concurrency control must be implemented at the application and infrastructure boundaries.

---

## 14. Financial Calculations

All financial quantities, prices, and monetary calculations use the decimal data type.

This avoids binary floating-point representation errors for ordinary decimal financial values.

### Notional Value

The notional value of an execution is calculated as:

```text
NotionalValue = Quantity × Price
```

### Total Executed Value

```text
TotalExecutedValue = Sum of all execution notional values
```

### Average Execution Price

```text
AverageExecutionPrice =
    TotalExecutedValue / FilledQuantity
```

The average execution price is weighted by executed quantity.

### Example

| Execution | Quantity | Price | Notional Value |
|---|---:|---:|---:|
| EXEC-001 | 40 | 150.00 | 6,000.00 |
| EXEC-002 | 30 | 151.00 | 4,530.00 |
| EXEC-003 | 30 | 152.00 | 4,560.00 |
| Total | 100 | - | 15,090.00 |

```text
AverageExecutionPrice = 15,090 / 100

AverageExecutionPrice = 150.90
```

### Financial Calculation Flow

```mermaid
flowchart TD
    E1["40 × 150 = 6,000"]
    E2["30 × 151 = 4,530"]
    E3["30 × 152 = 4,560"]

    E1 --> TOTAL["TotalExecutedValue = 15,090"]
    E2 --> TOTAL
    E3 --> TOTAL

    TOTAL --> AVG["15,090 / 100"]
    AVG --> RESULT["AverageExecutionPrice = 150.90"]

    style RESULT fill:#dcfce7,stroke:#16a34a,color:#166534
```

### Precision Strategy

- Use decimal for quantities and prices.
- Avoid float and double for financial amounts.
- Do not perform premature rounding.
- Return null for average execution price before the first execution.
- Preserve fractional quantities and prices.
- Normalize execution timestamps to UTC.
- Define database precision and scale explicitly during persistence implementation.

Decimal arithmetic still has finite precision and range. Instrument-specific tick sizes, lot sizes, and monetary rounding policies will be introduced separately when required.

---

## 15. Domain Invariants

Domain invariants are business rules that must remain valid throughout the lifecycle of an aggregate.

### Order Creation

- Order quantity must be positive.
- Trading symbol must not be empty.
- Order side must be valid.
- Order type must be valid.
- Market orders must not contain a limit price.
- Limit orders must contain a positive limit price.
- Newly created orders must have Pending status.
- Newly created orders must have zero executed quantity.

### Execution Creation

- Order identifier must not be empty.
- External execution identifier must not be empty.
- Execution quantity must be positive.
- Execution price must be positive.
- Execution timestamp must be provided.

### Execution Processing

- Execution must belong to the associated order.
- Filled quantity must not exceed original quantity.
- Remaining quantity must not become negative.
- Buy limit executions must not exceed the limit price.
- Sell limit executions must not be below the limit price.
- Identical executions must not be processed twice.
- Conflicting execution data must be rejected.
- Failed validation must not modify aggregate state.

### Order Lifecycle

- Only Pending orders can be marked as Submitted.
- New executions require Submitted or PartiallyFilled status.
- Filled orders cannot be cancelled.
- Partially filled orders cannot be rejected.
- Previously executed quantities must survive cancellation.
- Terminal orders cannot transition to another state.

---

## 16. Encapsulation

The domain model protects internal state through encapsulation.

### Implementation Principles

- Private property setters.
- Private constructors.
- Static factory methods.
- Private execution collection.
- Read-only public collection.
- Explicit business operations.

```mermaid
flowchart LR
    CLIENT[External Component]

    CLIENT --> METHOD[Public Domain Method]
    METHOD --> VALIDATION[Business Validation]
    VALIDATION --> STATE[Internal State]

    CLIENT -.->|Direct modification prohibited| STATE

    style STATE fill:#dbeafe,stroke:#2563eb,color:#1e40af
```

The execution collection cannot be modified directly through the public API.

All execution-related state changes must pass through ApplyExecution.

---

## 17. Error Handling

The Domain Layer uses standard .NET exceptions to communicate invalid operations and arguments.

| Exception | Purpose |
|---|---|
| ArgumentException | Invalid domain input |
| ArgumentNullException | Required argument is null |
| ArgumentOutOfRangeException | Invalid quantity, price, or enum value |
| InvalidOperationException | Invalid state transition or conflicting execution |

Exceptions are raised before aggregate state changes whenever domain validation fails.

The Application Layer will be responsible for translating domain errors into appropriate application responses.

The Domain Layer does not contain HTTP status codes, API response models, or messaging-specific error handling.

---

## 18. Unit Testing

The Domain Layer is tested independently using xUnit.

Unit tests verify business behavior without requiring databases, message brokers, web servers, or external trading systems.

### Test Architecture

```mermaid
flowchart LR
    TESTS[TradeFlow.Domain.Tests]

    TESTS --> OT[OrderTests]
    TESTS --> ET[ExecutionTests]

    OT --> O[Order]
    ET --> E[Execution]

    O --> E

    style TESTS fill:#dbeafe,stroke:#2563eb,color:#1e40af
```

### Test Coverage Areas

| Area | Tested Behavior |
|---|---|
| Order Creation | Valid and invalid orders |
| Execution Creation | Valid and invalid executions |
| State Transitions | Allowed and prohibited transitions |
| Partial Executions | Cumulative quantity updates |
| Full Executions | Transition to Filled |
| Overfill Protection | Quantity validation |
| Cancellation | Preservation of executed quantities |
| Rejection | Rejection state validation |
| Idempotency | Duplicate execution protection |
| Conflicting Executions | Quantity, price, and timestamp conflicts |
| Limit Price Protection | Buy and sell price restrictions |
| Terminal States | Prevention of invalid operations |
| Encapsulation | Read-only execution collection |
| Financial Precision | Fractional values and weighted average price |

### Planned Test Growth

```mermaid
xychart-beta
    title "Domain Unit Test Scenarios"
    x-axis ["Step 8", "Step 9", "Step 10", "Step 11", "Step 12", "Step 13", "Step 14"]
    y-axis "Test Scenarios" 0 --> 80
    bar [15, 19, 28, 39, 52, 58, 78]
```

Step 14 targets 78 unit test scenarios.

### Expected Test Distribution

| Test Class | Scenarios |
|---|---:|
| OrderTests | 65 |
| ExecutionTests | 13 |
| Total | 78 |

The final test count and execution results must be confirmed by running the test suite.

### Running Tests

From the repository root:

```bash
dotnet test TradeFlow.slnx
```

Run tests with detailed output:

```bash
dotnet test TradeFlow.slnx --verbosity normal
```

Run tests with code coverage:

```bash
dotnet test TradeFlow.slnx --collect:"XPlat Code Coverage"
```

### Testing Principles

- Arrange, Act, Assert.
- Test observable business behavior.
- Cover positive and negative scenarios.
- Verify that failed operations preserve aggregate state.
- Avoid unnecessary external dependencies.
- Keep domain tests deterministic and isolated where possible.

---

## 19. Design Decisions

| Decision | Rationale |
|---|---|
| Rich Domain Model | Keep business logic inside domain entities |
| Order Aggregate Root | Maintain consistency across order executions |
| Static Factory Methods | Prevent invalid initial entity states |
| Private Setters | Prevent uncontrolled state changes |
| Read-only Collection | Protect aggregate boundaries |
| Decimal Arithmetic | Preserve decimal financial precision |
| UTC Timestamps | Maintain consistent time representation |
| Explicit State Transitions | Prevent invalid lifecycle operations |
| Execution Idempotency | Protect against duplicate processing |
| Computed Properties | Avoid unnecessary duplicated financial values |
| Infrastructure Independence | Keep business logic portable and testable |

---

## 20. SOLID Principles

The Domain Layer applies SOLID principles where they provide practical benefits.

### Single Responsibility Principle

Order manages trading order behavior.

Execution represents an individual fill and its associated data.

### Open/Closed Principle

Future trading features can be introduced through deliberate extensions of the domain model.

### Liskov Substitution Principle

No domain inheritance hierarchy is currently required.

### Interface Segregation Principle

The domain avoids unnecessary interfaces and exposes focused business operations.

### Dependency Inversion Principle

The domain does not depend on infrastructure implementations.

The application and infrastructure boundaries will introduce abstractions where required.

---

## 21. Future Integration

The Domain Layer provides the business foundation for the planned TradeFlow architecture.

```mermaid
flowchart TD
    UI[Angular Trading Terminal]
    API[ASP.NET Core API]
    APP[Application Layer]
    DOM[Domain Layer]

    INF[Infrastructure Adapters]
    SQL[(SQL Server)]
    REDIS[(Redis)]
    MONGO[(MongoDB)]
    MQ[RabbitMQ]
    FIX[FIX Gateway]
    EX[Exchange Simulator]

    UI <-->|REST / SignalR| API
    API --> APP
    APP --> DOM
    APP <-->|Application Ports| INF

    INF --> SQL
    INF --> REDIS
    INF --> MONGO
    INF <--> MQ

    MQ <--> FIX
    FIX <-->|FIX 4.4| EX

    style DOM fill:#dcfce7,stroke:#16a34a,color:#166534
    style APP stroke-dasharray:5 5
    style API stroke-dasharray:5 5
    style INF stroke-dasharray:5 5
```

This diagram represents the planned runtime architecture rather than the current implementation or source-code dependency graph.

### Planned Application Use Cases

- Create Order
- Submit Order
- Cancel Order
- Process Execution
- Get Order
- Get Orders
- Get Order Executions

### Planned FIX Protocol Integration

| Domain Concept | FIX 4.4 Field |
|---|---|
| Client Order Identifier | ClOrdID (11) |
| External Execution Identifier | ExecID (17) |
| Symbol | Symbol (55) |
| Order Side | Side (54) |
| Order Type | OrdType (40) |
| Order Quantity | OrderQty (38) |
| Limit Price | Price (44) |
| Execution Quantity | LastQty (32) |
| Execution Price | LastPx (31) |
| Cumulative Quantity | CumQty (14) |
| Average Execution Price | AvgPx (6) |
| Execution Timestamp | TransactTime (60) |
| Order Status | OrdStatus (39) |

The FIX Gateway will translate protocol-specific messages into application operations and domain concepts.

The Domain Layer will remain independent of FIX message structures.

---

## 22. MVP Limitations

The current domain model intentionally focuses on the core trading order lifecycle.

The following features are outside the current domain scope:

- Order amendments and replacements.
- Pending cancellation states.
- Trade corrections and trade busts.
- Late execution reconciliation.
- Multiple trading venues.
- Time-in-force policies.
- Portfolio and position management.
- Pre-trade risk management.
- Currency conversion.
- Commission and fee calculations.
- Instrument-specific tick and lot sizes.
- Database-level concurrency control.
- Persistent execution deduplication.
- Transactional Outbox implementation.

These capabilities will be introduced incrementally according to the project roadmap.

---

## 23. Development Status

| Component | Status |
|---|---|
| Order Entity | Implemented |
| Execution Entity | Implemented |
| Order Lifecycle | Implemented |
| Order Aggregate | Implemented |
| Partial and Full Executions | Implemented |
| Execution Idempotency | Implemented |
| Limit Price Protection | Step 14 |
| Active Quantity | Step 14 |
| Domain Hardening Tests | Step 14 |
| Domain Documentation | Step 14 |
| Application Layer | Planned |
| Infrastructure Layer | Planned |
| REST API | Planned |
| FIX Gateway | Planned |
| Exchange Simulator | Planned |

---

## 24. Summary

The TradeFlow Domain Layer establishes a consistent and infrastructure-independent foundation for electronic trading operations.

The model demonstrates practical implementation of:

- Domain-Driven Design.
- Aggregate Roots and Entities.
- Rich Domain Models.
- Business Invariants.
- State Machines.
- Encapsulation.
- Idempotent Processing.
- Financial Calculations.
- Automated Unit Testing.

The next development phase introduces the Application Layer, which will orchestrate trading use cases and coordinate interactions between the domain model and external infrastructure.

---

[Back to Project README](../../README.md)
