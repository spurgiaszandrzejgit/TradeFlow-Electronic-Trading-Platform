# TradeFlow — Electronic Trading Platform

![.NET](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)
![C%23](https://img.shields.io/badge/C%23-Backend-239120)
![Angular](https://img.shields.io/badge/Angular-Frontend-DD0031?logo=angular)
![SQL Server](https://img.shields.io/badge/SQL%20Server-Database-CC2927)
![RabbitMQ](https://img.shields.io/badge/RabbitMQ-Messaging-FF6600?logo=rabbitmq&logoColor=white)
![FIX](https://img.shields.io/badge/FIX-4.4-0078D4)
![Docker](https://img.shields.io/badge/Docker-Containers-2496ED?logo=docker&logoColor=white)
![Status](https://img.shields.io/badge/Status-In%20Development-yellow)

A production-inspired electronic trading platform built with .NET 10, Angular, FIX 4.4, and event-driven architecture.

TradeFlow simulates the core workflows of modern electronic trading systems, including order management, trade execution, asynchronous message processing, portfolio management, and real-time trading updates.

The project focuses on practical software engineering challenges found in financial technology, investment banking, brokerage platforms, and distributed trading systems.

> **Project Status:** Active development. The Domain Layer and initial Application Layer (manual CQRS) are implemented. All 184 unit tests passed on 2026-11-30. MediatR integration is the next milestone; infrastructure, messaging, and frontend components remain planned.

---

## Table of Contents

- [Project Objectives](#project-objectives)
- [Core Features](#core-features)
- [Technology Stack](#technology-stack)
- [System Architecture](#system-architecture)
- [Software Architecture](#software-architecture)
- [Application Layer](#application-layer)
- [Domain Model](#domain-model)
- [Order Lifecycle](#order-lifecycle)
- [Order Processing Flow](#order-processing-flow)
- [Execution Processing](#execution-processing)
- [Financial Calculations](#financial-calculations)
- [FIX Protocol Integration](#fix-protocol-integration)
- [Messaging and Reliability](#messaging-and-reliability)
- [Data Architecture](#data-architecture)
- [Trading Terminal](#trading-terminal)
- [Security](#security)
- [Observability](#observability)
- [Project Structure](#project-structure)
- [Testing](#testing)
- [Getting Started](#getting-started)
- [Technical Documentation](#technical-documentation)
- [Development Roadmap](#development-roadmap)
- [Engineering Principles](#engineering-principles)
- [Project Scope](#project-scope)
- [Author](#author)

---

## Project Objectives

TradeFlow is designed to demonstrate the implementation of a modern electronic trading platform using enterprise software engineering practices.

The primary objectives are:

- Implement a consistent and extensible trading domain model.
- Support Market and Limit order workflows.
- Simulate communication with an external trading venue.
- Implement FIX 4.4 protocol integration.
- Process trading events asynchronously.
- Maintain financial and transactional consistency.
- Handle duplicate messages safely.
- Provide real-time order and portfolio updates.
- Implement automated testing and continuous integration.
- Demonstrate production-oriented security and observability practices.

---

## Core Features

### Order Management

- Market orders.
- Limit orders.
- Buy and Sell operations.
- Order lifecycle management.
- Partial and full executions.
- Order cancellation.
- Order rejection.
- Limit price validation.
- Overfill protection.

### Trade Execution

- Individual execution tracking.
- External execution identifiers.
- Cumulative executed quantities.
- Weighted average execution prices.
- Execution history.
- Duplicate execution detection.
- Conflicting execution validation.

### Planned Trading Capabilities

- FIX 4.4 trading gateway.
- Exchange simulator.
- Portfolio and position management.
- Account balances.
- Asynchronous order submission.
- Real-time trading updates.
- Persistent execution history.
- Transactional message processing.

---

## Technology Stack

The following stack represents the selected technologies for the TradeFlow MVP. Not all components have been implemented yet.

| Category | Technology | Purpose |
|---|---|---|
| Backend | C# / .NET 10 | Core application development |
| Web API | ASP.NET Core | REST API |
| Architecture | Clean Architecture | Separation of responsibilities |
| Domain Modeling | DDD | Business logic and consistency |
| Persistence | EF Core | Object-relational mapping |
| Relational Database | SQL Server | Transactional data |
| Document Database | MongoDB | Selected event and diagnostic documents |
| Distributed Cache | Redis | Caching and read optimization |
| Messaging | RabbitMQ | Asynchronous communication |
| Messaging Framework | MassTransit | Message consumers and publishers |
| Trading Protocol | FIX 4.4 | Trading communication |
| FIX Engine | QuickFIX/n | FIX session and message handling |
| Frontend | Angular | Trading terminal |
| Real-time Communication | SignalR | Live order and portfolio updates |
| Logging | Serilog | Structured logging |
| Observability | OpenTelemetry | Traces, metrics, and diagnostics |
| Unit Testing | xUnit | Automated unit tests |
| Containerization | Docker | Containerized services |
| Orchestration | Docker Compose | Local development environment |
| CI/CD | GitHub Actions | Automated builds and tests |
| Documentation | Markdown / Mermaid | Technical documentation |

---

## System Architecture

The following diagram represents the target MVP runtime architecture.

```mermaid
flowchart TD
    TRADER[Trader]

    TRADER --> UI

    subgraph Presentation
        UI[Angular Trading Terminal]
    end

    subgraph TradingPlatform[TradeFlow Trading Platform]
        API[ASP.NET Core API]
        APP[Application Layer]
        DOM[Domain Layer]
        INF[Infrastructure Adapters]
        OUTBOX[Outbox Publisher]
        CONSUMER[Execution Consumer]

        API --> APP
        APP --> DOM
        APP --> INF
        CONSUMER --> APP
    end

    subgraph DataPlatform[Data Platform]
        SQL[(SQL Server)]
        REDIS[(Redis)]
        MONGO[(MongoDB)]
    end

    subgraph Messaging
        MQ[RabbitMQ]
    end

    subgraph TradingConnectivity[Trading Connectivity]
        FIX[FIX Gateway - QuickFIX/n]
        EX[Exchange Simulator]
    end

    UI <-->|REST / SignalR| API

    INF --> SQL
    INF --> REDIS
    INF --> MONGO

    OUTBOX --> SQL
    OUTBOX --> MQ

    MQ --> CONSUMER
    MQ <--> FIX
    FIX <-->|FIX 4.4| EX

    style DOM fill:#dcfce7,stroke:#16a34a,color:#166534
    style APP fill:#dcfce7,stroke:#16a34a,color:#166534
```

The architecture separates trading business logic from communication protocols, persistence, messaging, and presentation concerns.

The Domain Layer and initial Application Layer are implemented. The remaining runtime components represent the planned MVP architecture.

---

## Software Architecture

TradeFlow follows Clean Architecture principles combined with Domain-Driven Design.

### Dependency Direction

```mermaid
flowchart TD
    API[TradeFlow.Api]
    APP[TradeFlow.Application]
    DOM[TradeFlow.Domain]
    INF[TradeFlow.Infrastructure]

    API --> APP
    API --> INF
    APP --> DOM
    INF --> APP
    INF --> DOM

    style DOM fill:#dcfce7,stroke:#16a34a,color:#166534
    style APP fill:#dbeafe,stroke:#2563eb,color:#1e40af
    style INF fill:#fef3c7,stroke:#d97706,color:#92400e
```

The arrows represent source-code dependencies.

### Domain Layer

Responsible for:

- Domain entities.
- Aggregate roots.
- Business invariants.
- Trading calculations.
- Order state transitions.
- Execution validation.
- Domain-level idempotency.


## Application Layer

**Status: Initial implementation completed — Step 18**

The Application Layer coordinates business use cases
and defines contracts for external dependencies.

It follows a manual CQRS approach and remains independent
of concrete persistence and messaging technologies.

### Application Architecture

```mermaid
flowchart TD
    C[Caller]

    C --> CH[Command Handlers]
    C --> QH[Query Handlers]

    CH --> D[Domain Layer]
    CH --> WR[IOrderRepository]
    CH --> UOW[IUnitOfWork]

    QH --> WR
    QH --> RR[IOrderReadRepository]
    QH --> DTO[Application DTOs]

    WR -. Future implementation .-> INF[Infrastructure Layer]
    RR -. Future implementation .-> INF
    UOW -. Future implementation .-> INF

    INF -.-> DB[(SQL Server)]
```

### Implemented Use Cases

| Use Case | Type | Status |
|---|---|---|
| CreateOrder | Command | Implemented |
| CancelOrder | Command | Implemented — local cancellation |
| SubmitOrder | Command | Implemented — dispatch confirmation |
| ProcessExecution | Command | Implemented |
| GetOrder | Query | Implemented |
| GetOrders | Query | Implemented |

### Implemented Capabilities

- Manual CQRS.
- Command and query handlers.
- Constructor-based dependency injection.
- Repository abstractions.
- Unit of Work abstraction.
- Separate read and write repository contracts.
- Application DTOs and mapping.
- Paginated order searches.
- Combined order filtering.
- Deterministic sorting.
- Application input validation.
- Cancellation token propagation.
- Exception propagation.
- Infrastructure-independent unit tests.

### Order Search

The GetOrders use case supports:

| Parameter | Responsibility |
|---|---|
| Symbol | Filter by trading instrument |
| Status | Filter by order status |
| Side | Filter by order direction |
| Type | Filter by order type |
| PageNumber | Select result page |
| PageSize | Control page size |
| SortDirection | Control chronological ordering |

The default query returns the first page
with a page size of 20 and descending sorting.

### Persistence Abstractions

| Contract | Responsibility |
|---|---|
| IOrderRepository | Domain aggregate access |
| IOrderReadRepository | Filtered and paginated order searches |
| IUnitOfWork | Persistence coordination |

Concrete implementations using EF Core
and SQL Server remain planned.

### Next Development Step

The existing manual CQRS implementation will
be refactored using MediatR.

The refactoring will introduce request dispatching
and reusable pipeline behaviors while preserving
existing application behavior.

See [Application Layer Documentation](docs/application/application-layer.md)
for detailed architecture, use case flows,
implementation decisions, and testing strategy.


### Infrastructure Layer

Planned responsibilities:

- Database persistence.
- EF Core configurations.
- Repository implementations.
- Message publishing.
- Transactional Outbox.
- External system integrations.
- Caching.

### Presentation Layer

Planned responsibilities:

- REST API endpoints.
- Request and response models.
- Authentication and authorization.
- Error handling.
- SignalR communication.
- Angular trading terminal.

---

## Domain Model

The Domain Layer represents the core business logic of TradeFlow.

The Order entity acts as the aggregate root and maintains consistency across all associated executions.

### Aggregate Structure

```mermaid
flowchart TD
    APP[Application Use Cases]

    subgraph AGG[Order Aggregate Boundary]
        O[Order - Aggregate Root]

        E1[Execution 1]
        E2[Execution 2]
        EN[Execution N]

        O --> E1
        O --> E2
        O --> EN
    end

    APP --> O

    style O fill:#dbeafe,stroke:#2563eb,color:#1e40af
    style E1 fill:#dcfce7,stroke:#16a34a,color:#166534
    style E2 fill:#dcfce7,stroke:#16a34a,color:#166534
    style EN fill:#dcfce7,stroke:#16a34a,color:#166534
```

### UML Class Diagram

The diagram includes the domain hardening changes introduced in Step 14.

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
        +Create() Order
        +MarkSubmitted() void
        +ApplyExecution(Execution execution) void
        +Cancel() void
        +Reject() void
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

### Domain Design Patterns

| Pattern | Implementation |
|---|---|
| Aggregate Root | Order |
| Entity | Order and Execution |
| Factory Method | Static Create methods |
| Rich Domain Model | Business behavior inside entities |
| State Machine | Controlled order lifecycle |
| Encapsulation | Private setters and read-only collections |
| Domain Invariants | Business validation |
| Idempotency | External execution identifier validation |

For detailed information, see the [Domain Layer Documentation](docs/domain/order-aggregate.md).

---

## Order Lifecycle

TradeFlow implements a controlled order state machine.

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

### Order States

| Status | Description |
|---|---|
| Pending | Order created but not yet submitted |
| Submitted | Order submitted to the trading system |
| PartiallyFilled | Order partially executed |
| Filled | Entire requested quantity executed |
| Cancelled | Remaining active quantity cancelled |
| Rejected | Order rejected before execution |

Filled, Cancelled, and Rejected represent terminal states in the MVP domain model.

Previously processed identical executions can be replayed without changing terminal order state.

---

## Order Processing Flow

The following sequence diagram illustrates the planned end-to-end trading workflow.

```mermaid
sequenceDiagram
    autonumber

    actor Trader

    participant UI as Angular Terminal
    participant API as REST API
    participant APP as Application Layer
    participant DB as SQL Server
    participant OUTBOX as Outbox Publisher
    participant MQ as RabbitMQ
    participant FIX as FIX Gateway
    participant EX as Exchange Simulator
    participant CON as Execution Consumer

    Trader->>UI: Create order
    UI->>API: POST /api/orders
    API->>APP: CreateOrder command

    APP->>APP: Validate and create Order
    APP->>DB: Save Order and Outbox message atomically
    DB-->>APP: Transaction committed

    APP-->>API: Order created
    API-->>UI: HTTP 201 Created

    OUTBOX->>DB: Read pending messages
    OUTBOX->>MQ: Publish SubmitOrder message

    MQ->>FIX: SubmitOrder
    FIX->>EX: NewOrderSingle (35=D)

    EX-->>FIX: ExecutionReport (35=8)
    FIX->>MQ: Publish execution event

    MQ->>CON: Execution event
    CON->>APP: ProcessExecution

    APP->>DB: Load Order Aggregate
    APP->>APP: Validate and apply execution
    APP->>DB: Persist updated aggregate

    Note over APP,DB: Commit execution changes

    APP-->>CON: Processing completed
    CON-->>MQ: Acknowledge message

    APP-->>UI: SignalR update via notification adapter
    UI-->>Trader: Updated order status
```

The order is initially persisted independently of external trade execution.

Asynchronous processing allows the trading platform to communicate with external trading systems without blocking the original HTTP request.

The exact message contracts, submission confirmation, transaction boundaries, and notification delivery mechanisms will be finalized during implementation.

---

## Execution Processing

An order may be executed through multiple individual fills.

### Example

A trader submits a Market Buy order for 100 AAPL shares.

```mermaid
flowchart TD
    O["BUY 100 AAPL"]

    O --> E1["EXEC-001<br/>40 shares at $150"]
    O --> E2["EXEC-002<br/>30 shares at $151"]
    O --> E3["EXEC-003<br/>30 shares at $152"]

    E1 --> R["Filled Quantity: 100<br/>Total Value: $15,090<br/>Average Price: $150.90"]
    E2 --> R
    E3 --> R

    style O fill:#dbeafe,stroke:#2563eb,color:#1e40af
    style R fill:#dcfce7,stroke:#16a34a,color:#166534
```

| Execution | Quantity | Price | Cumulative Quantity |
|---|---:|---:|---:|
| EXEC-001 | 40 | 150.00 | 40 |
| EXEC-002 | 30 | 151.00 | 70 |
| EXEC-003 | 30 | 152.00 | 100 |

### Business Invariants

- Order quantity must be positive.
- Execution quantity and price must be positive.
- Executions must belong to the associated order.
- Cumulative executed quantity cannot exceed original order quantity.
- Market orders must not contain a limit price.
- Limit orders must contain a positive limit price.
- Buy limit executions must not exceed the limit price.
- Sell limit executions must not be below the limit price.
- Terminal orders cannot accept new executions.
- Cancellation preserves completed executions.
- Duplicate executions must not modify the aggregate.
- Failed validation must preserve existing aggregate state.

### Execution Validation Flow

```mermaid
flowchart TD
    START([ApplyExecution])

    START --> OWNER{Valid execution and OrderId?}

    OWNER -->|No| ERROR[Throw exception]
    OWNER -->|Yes| DUP{Duplicate execution?}

    DUP -->|Yes| SAME{Identical data?}
    SAME -->|Yes| IGNORE[Return without changes]
    SAME -->|No| ERROR

    DUP -->|No| STATUS{Valid order status?}

    STATUS -->|No| ERROR
    STATUS -->|Yes| QTY{Quantity valid?}

    QTY -->|No| ERROR
    QTY -->|Yes| PRICE{Execution price valid?}

    PRICE -->|No| ERROR
    PRICE -->|Yes| APPLY[Apply execution]

    APPLY --> FULL{Fully executed?}

    FULL -->|Yes| FILLED[Filled]
    FULL -->|No| PARTIAL[PartiallyFilled]

    style ERROR fill:#fee2e2,stroke:#dc2626,color:#991b1b
    style IGNORE fill:#fef3c7,stroke:#d97706,color:#92400e
    style FILLED fill:#dcfce7,stroke:#16a34a,color:#166534
```

The validation flow includes the limit price protection introduced during domain hardening.

Invalid external execution reports will require separate reconciliation and operational handling.

---

## Financial Calculations

TradeFlow uses decimal arithmetic for financial quantities, prices, and monetary values.

### Example Calculation

| Execution | Quantity | Price | Notional Value |
|---|---:|---:|---:|
| EXEC-001 | 40 | 150.00 | 6,000.00 |
| EXEC-002 | 30 | 151.00 | 4,530.00 |
| EXEC-003 | 30 | 152.00 | 4,560.00 |
| **Total** | **100** | | **15,090.00** |

```text
NotionalValue = Quantity × Price

TotalExecutedValue = Sum of execution notional values

AverageExecutionPrice = TotalExecutedValue / FilledQuantity

AverageExecutionPrice = 15,090 / 100

AverageExecutionPrice = 150.90
```

### Financial Precision

- Decimal arithmetic.
- Weighted average execution prices.
- Fractional quantities and prices.
- No premature rounding.
- Explicit database precision and scale planned.
- UTC timestamp normalization.

### Quantity Semantics

| Property | Description |
|---|---|
| Quantity | Original requested quantity |
| FilledQuantity | Cumulative executed quantity |
| RemainingQuantity | Original quantity minus executed quantity |
| ActiveQuantity | Unfilled quantity in non-terminal orders |

For example, cancelling an order after executing 40 out of 100 shares preserves the executed quantity of 40 and the unfilled quantity of 60, while reducing the active quantity to zero.

---

## FIX Protocol Integration

**Status: Planned**

TradeFlow will use QuickFIX/n to communicate with an exchange simulator through FIX 4.4.

FIX (Financial Information eXchange) is a standardized messaging protocol widely used in electronic trading systems.

### FIX Communication

```mermaid
sequenceDiagram
    participant TF as TradeFlow FIX Gateway
    participant EX as Exchange Simulator

    TF->>EX: Logon (35=A)
    EX-->>TF: Logon (35=A)

    TF->>EX: NewOrderSingle (35=D)

    EX-->>TF: ExecutionReport - New
    EX-->>TF: ExecutionReport - Partial Fill
    EX-->>TF: ExecutionReport - Fill

    TF->>EX: Logout (35=5)
    EX-->>TF: Logout (35=5)
```

### Planned FIX Messages

| Message | MsgType | Purpose |
|---|---|---|
| Logon | A | Establish FIX session |
| Logout | 5 | Terminate FIX session |
| Heartbeat | 0 | Maintain session connectivity |
| TestRequest | 1 | Verify session responsiveness |
| NewOrderSingle | D | Submit trading order |
| ExecutionReport | 8 | Report order status and executions |
| OrderCancelRequest | F | Request order cancellation |
| OrderCancelReject | 9 | Report unsuccessful cancellation |

### FIX Field Mapping

| FIX Field | Tag | Domain Concept |
|---|---:|---|
| ClOrdID | 11 | Client order identifier |
| ExecID | 17 | External execution identifier |
| Symbol | 55 | Financial instrument |
| Side | 54 | Order direction |
| OrdType | 40 | Order type |
| OrderQty | 38 | Original quantity |
| Price | 44 | Limit price |
| LastQty | 32 | Individual execution quantity |
| LastPx | 31 | Individual execution price |
| CumQty | 14 | Cumulative executed quantity |
| LeavesQty | 151 | Remaining active quantity |
| AvgPx | 6 | Average execution price |
| OrdStatus | 39 | Order status |
| ExecType | 150 | Execution report purpose |
| TransactTime | 60 | Transaction timestamp |

Protocol-specific messages will be translated into application operations without introducing FIX dependencies into the Domain Layer.

---

## Messaging and Reliability

**Status: Planned**

TradeFlow will use RabbitMQ and MassTransit for asynchronous communication between trading components.

### Event-Driven Architecture

```mermaid
flowchart LR
    APP[Application Layer]

    APP --> OUTBOX[Transactional Outbox]

    OUTBOX --> PUB[Outbox Publisher]

    PUB --> MQ[RabbitMQ]

    MQ --> FIX[FIX Gateway]
    MQ --> CON[Execution Consumer]

    FIX --> MQ
    CON --> APP
```

### Planned Message Contracts

| Message | Category | Purpose |
|---|---|---|
| SubmitOrder | Command | Submit an order to the trading gateway |
| CancelOrder | Command | Request order cancellation |
| OrderSubmitted | Event | Report order submission |
| OrderRejected | Event | Report order rejection |
| ExecutionReceived | Event | Report individual execution |
| OrderCancelled | Event | Report confirmed cancellation |
| OrderFilled | Event | Report completed execution |

Message names are provisional and will be finalized during application and messaging design.

### Transactional Outbox

The Transactional Outbox pattern will be used to reduce the risk of inconsistent database and message broker operations.

```mermaid
flowchart TD
    CMD[Create Order]

    CMD --> TX

    subgraph TX[Single Database Transaction]
        ORDER[Insert Order]
        MSG[Insert Outbox Message]
    end

    TX --> COMMIT[Commit Transaction]

    COMMIT --> DB[(SQL Server)]

    PUB[Background Outbox Publisher] --> DB
    PUB --> MQ[RabbitMQ]

    MQ --> CON[Message Consumer]
```

### Reliability Patterns

- Transactional Outbox.
- Idempotent consumers.
- Message retries.
- Dead-letter queues.
- Correlation identifiers.
- Persistent execution deduplication.
- Optimistic concurrency control.
- Explicit transaction boundaries.

Domain-level execution idempotency is already implemented. Distributed reliability mechanisms remain planned.

---

## Data Architecture

**Status: Planned**

TradeFlow will use different storage technologies according to their responsibilities.

```mermaid
flowchart TD
    APP[TradeFlow Application]

    APP --> INF[Infrastructure Adapters]

    INF --> SQL[(SQL Server)]
    INF --> REDIS[(Redis)]
    INF --> MONGO[(MongoDB)]

    SQL --> S1[Orders]
    SQL --> S2[Executions]
    SQL --> S3[Portfolio Data]
    SQL --> S4[Outbox Messages]

    REDIS --> R1[Cached Read Models]
    REDIS --> R2[Temporary Data]

    MONGO --> M1[Selected Event Documents]
    MONGO --> M2[Diagnostic Documents]
```

### Storage Responsibilities

| Technology | Responsibility |
|---|---|
| SQL Server | Authoritative transactional business data |
| Redis | Caching and temporary read optimization |
| MongoDB | Selected document-oriented event and diagnostic data |

SQL Server will remain the authoritative source for orders and executions.

Additional storage technologies will be introduced only where their usage provides practical value.

---

## Trading Terminal

**Status: Planned**

The Angular frontend will provide a web-based trading terminal.

### Planned Features

- Order creation form.
- Market and Limit order selection.
- Buy and Sell operations.
- Active orders.
- Order history.
- Execution history.
- Portfolio overview.
- Account balances.
- Real-time order status updates.
- Real-time execution notifications.

### Real-time Communication

```mermaid
flowchart LR
    EVENT[Trading Event]

    EVENT --> APP[Application Layer]

    APP --> NOTIFY[Notification Adapter]

    NOTIFY --> HUB[SignalR Hub]

    HUB --> UI[Angular Trading Terminal]

    UI --> ORDERS[Orders]
    UI --> EXEC[Executions]
    UI --> PORT[Portfolio]
```

Frontend screenshots and demonstration materials will be added after the trading terminal is implemented.

---

## Security

**Status: Planned**

Security will be implemented across the application and infrastructure boundaries.

Planned security practices include:

- Authentication and authorization.
- JWT-based API authentication.
- Role-based access control.
- Input validation.
- Secure configuration management.
- Environment-based secrets.
- HTTPS communication.
- Protection against unauthorized order operations.
- Dependency vulnerability scanning.
- Sensitive data protection in logs.

The Domain Layer currently provides business input validation and protection against invalid state changes.

---

## Observability

**Status: Planned**

TradeFlow will implement production-oriented observability practices.

```mermaid
flowchart TD
    API[Trading API]
    FIX[FIX Gateway]
    WORKER[Background Workers]

    API --> OTEL[OpenTelemetry]
    FIX --> OTEL
    WORKER --> OTEL

    OTEL --> LOGS[Logs]
    OTEL --> METRICS[Metrics]
    OTEL --> TRACES[Distributed Traces]

    LOGS --> MON[Observability Backend]
    METRICS --> MON
    TRACES --> MON
```

### Planned Capabilities

- Structured logging with Serilog.
- Distributed tracing with OpenTelemetry.
- Correlation identifiers.
- Application metrics.
- Health checks.
- Message processing diagnostics.
- FIX session diagnostics.
- Order processing latency monitoring.
- Error and failure tracking.

The observability backend will be selected during implementation.

---

## Project Structure

### Current Solution

```text
TradeFlow/
├── src/
│   ├── TradeFlow.Domain/
│   │   ├── Entities/
│   │   ├── Enums/
│   │   └── TradeFlow.Domain.csproj
│   └── TradeFlow.Application/
│       ├── Abstractions/
│       ├── Common/
│       ├── Exceptions/
│       ├── Orders/
│       │   ├── Commands/
│       │   │   ├── CreateOrder/
│       │   │   ├── CancelOrder/
│       │   │   ├── SubmitOrder/
│       │   │   └── ProcessExecution/
│       │   ├── Queries/
│       │   │   ├── GetOrder/
│       │   │   └── GetOrders/
│       │   ├── DTOs/
│       │   └── Mapping/
│       └── TradeFlow.Application.csproj
├── tests/
│   ├── TradeFlow.Domain.Tests/
│   └── TradeFlow.Application.Tests/
│       ├── Fakes/
│       └── Orders/
├── docs/
│   ├── domain/
│   └── application/
├── global.json
├── TradeFlow.slnx
└── README.md
```

The tree shows the main projects and directories, not every file.
Infrastructure and runtime projects remain planned.

### Target Solution Structure

```text
TradeFlow/
├── src/
│   ├── TradeFlow.Domain/
│   ├── TradeFlow.Application/
│   ├── TradeFlow.Infrastructure/
│   ├── TradeFlow.Api/
│   ├── TradeFlow.FixGateway/
│   └── TradeFlow.ExchangeSimulator/
│
├── tests/
│   ├── TradeFlow.Domain.Tests/
│   ├── TradeFlow.Application.Tests/
│   └── TradeFlow.IntegrationTests/
│
├── frontend/
│   └── tradeflow-terminal/
│
├── docs/
│   ├── architecture/
│   ├── domain/
│   ├── adr/
│   └── images/
│
├── deploy/
├── .github/
│   └── workflows/
│
├── docker-compose.yml
├── TradeFlow.slnx
└── README.md
```

The target structure is provisional and will evolve according to actual implementation requirements.

---

## Testing

TradeFlow follows a layered testing strategy using xUnit.

Last verified: 2026-11-30.

| Test Project | Passed | Failed |
|---|---:|---:|
| TradeFlow.Domain.Tests | 78 | 0 |
| TradeFlow.Application.Tests | 106 | 0 |
| **Total** | **184** | **0** |

All 184 unit tests passed. This is a test success rate, not a code coverage measurement.

```mermaid
pie showData
    title Unit Test Distribution
    "Domain Layer" : 78
    "Application Layer" : 106
```

### Domain Unit Tests

The existing xUnit test suite covers:

- Order creation.
- Execution creation.
- Invalid input validation.
- Order state transitions.
- Partial and full executions.
- Order cancellation.
- Order rejection.
- Overfill protection.
- Duplicate execution processing.
- Conflicting execution data.
- Weighted average execution prices.

Step 14 extends the suite with:

- Limit price protection.
- Active quantity semantics.
- Terminal state validation.
- Collection encapsulation.
- Additional idempotency scenarios.
- Financial precision tests.

### Application Unit Tests

| Test Class | Passed |
|---|---:|
| CreateOrderHandlerTests | 12 |
| CancelOrderHandlerTests | 16 |
| SubmitOrderHandlerTests | 16 |
| ProcessExecutionHandlerTests | 27 |
| GetOrderHandlerTests | 16 |
| GetOrdersHandlerTests | 19 |
| **Total** | **106** |

Application tests use FakeOrderRepository, FakeOrderReadRepository,
and FakeUnitOfWork to isolate persistence dependencies.
They cover use case coordination, validation, dependency failures,
cancellation, DTO mapping, and order search behavior.

### Test Suite Growth

```mermaid
xychart-beta
    title "TradeFlow Unit Test Growth"
    x-axis ["Step 8", "Step 9", "Step 10", "Step 11", "Step 12", "Step 13", "Step 14", "Step 18"]
    y-axis "Unit Tests" 0 --> 200
    bar [15, 19, 28, 39, 52, 58, 78, 184]
```

Historical counts are development milestones; the latest verified total is 184.

### Testing Limitations

Fake repository tests do not establish EF Core query correctness,
SQL Server transaction guarantees, or distributed reliability.
These require dedicated integration tests.

### Planned Integration Tests

- EF Core persistence.
- SQL Server transactions.
- Repository implementations.
- REST API endpoints.
- RabbitMQ message processing.
- Transactional Outbox.
- FIX session communication.
- Persistent idempotency.
- Concurrent execution processing.

### Planned End-to-End Tests

- Create and submit order.
- Receive partial executions.
- Complete order execution.
- Cancel active order.
- Reject invalid order.
- Update portfolio.
- Display real-time trading updates.

---

## Getting Started

### Current Prerequisites

- .NET 10 SDK.
- Git.
- Visual Studio or another compatible IDE.

### Clone Repository

```bash
git clone https://github.com/spurgiaszandrzejgit/TradeFlow-Electronic-Trading-Platform.git
```

```bash
cd TradeFlow-Electronic-Trading-Platform
```

### Restore Dependencies

```bash
dotnet restore TradeFlow.slnx
```

### Build Solution

```bash
dotnet build TradeFlow.slnx
```

### Run Unit Tests

```bash
dotnet test TradeFlow.slnx
```

### Run Tests with Code Coverage

```bash
dotnet test TradeFlow.slnx --collect:"XPlat Code Coverage"
```

### Current Runtime Status

The current implementation contains the core domain model, six application use cases, manual CQRS, repository contracts, DTOs, paginated order search, and 184 passing unit tests.

A runnable REST API, trading terminal, exchange simulator, and Docker Compose environment will be introduced in subsequent development phases.

### Future Local Environment

The complete local environment is planned to include:

- ASP.NET Core API.
- Angular trading terminal.
- SQL Server.
- RabbitMQ.
- Redis.
- MongoDB.
- FIX Gateway.
- Exchange Simulator.
- Observability components.

Docker Compose startup instructions will be added when the required configuration is implemented.

---

## Technical Documentation

Detailed technical documentation is maintained separately from the main README.

| Document | Description | Status |
|---|---|---|
| [Domain Layer](docs/domain/order-aggregate.md) | Domain model, aggregates, business invariants, lifecycle, execution processing, and unit tests | Step 14 |
| [Application Layer](docs/application/application-layer.md) | CQRS, use cases, persistence contracts, DTOs, and unit tests | Step 18 documentation |
| System Architecture | Detailed component architecture | Planned |
| Database Design | Entity relationships and persistence strategy | Planned |
| FIX Protocol | FIX messages and session management | Planned |
| Messaging Architecture | RabbitMQ, MassTransit, and reliability patterns | Planned |
| Trading Terminal | Frontend architecture and workflows | Planned |
| Observability | Logging, metrics, and distributed tracing | Planned |
| Deployment | Docker and CI/CD configuration | Planned |
| Architecture Decision Records | Architectural decisions and trade-offs | Maintained incrementally |

Documentation will evolve together with the implementation.

---

## Development Roadmap

### Phase 1 — Domain Layer

- [x] Solution and project setup.
- [x] Domain project.
- [x] Domain unit test project.
- [x] Order entity.
- [x] Execution entity.
- [x] Order lifecycle.
- [x] Partial and full executions.
- [x] Order cancellation and rejection.
- [x] Order aggregate.
- [x] Execution idempotency.
- [x] Domain hardening.
- [x] Final domain test verification.
- [x] Domain documentation.

### Phase 2 — Application Layer

#### Initial implementation — Steps 15–18

- [x] Application project setup.
- [x] Repository and Unit of Work contracts.
- [x] Application test project and manual test doubles.
- [x] Manual CQRS.
- [x] CreateOrder, CancelOrder, SubmitOrder, and ProcessExecution commands.
- [x] GetOrder and GetOrders queries.
- [x] Application DTOs and mapping.
- [x] Separate read and write repository contracts.
- [x] Filtering, sorting, and pagination.
- [x] Application input validation and cancellation support.
- [x] Initial application unit tests and solution test verification.
- [x] Initial Application Layer documentation.

#### MediatR integration — Step 19

- [ ] MediatR integration and dependency injection registration.
- [ ] Command and query migration.
- [ ] Pipeline behaviors for validation and logging.
- [ ] Regression and pipeline tests.
- [ ] Architecture documentation update.

#### Application Layer finalization

- [ ] Transaction and Outbox contracts.
- [ ] Application layer final review.
- [ ] Final application test verification and documentation.

### Phase 3 — Persistence

- [ ] Infrastructure project.
- [ ] EF Core configuration.
- [ ] SQL Server integration.
- [ ] Database migrations.
- [ ] Repository implementations.
- [ ] Aggregate persistence.
- [ ] Optimistic concurrency.
- [ ] Persistent execution deduplication.
- [ ] Database integration tests.

### Phase 4 — REST API

- [ ] ASP.NET Core Web API.
- [ ] Order endpoints.
- [ ] Execution endpoints.
- [ ] Portfolio endpoints.
- [ ] Request validation.
- [ ] Error handling.
- [ ] Authentication and authorization.
- [ ] OpenAPI documentation.
- [ ] API integration tests.

### Phase 5 — FIX and Exchange Simulator

- [ ] QuickFIX/n integration.
- [ ] FIX session configuration.
- [ ] NewOrderSingle processing.
- [ ] ExecutionReport processing.
- [ ] Order cancellation.
- [ ] Exchange simulator.
- [ ] Partial execution simulation.
- [ ] FIX integration tests.

### Phase 6 — Messaging

- [ ] RabbitMQ integration.
- [ ] MassTransit configuration.
- [ ] Message contracts.
- [ ] Message consumers.
- [ ] Transactional Outbox.
- [ ] Retry policies.
- [ ] Dead-letter queues.
- [ ] Persistent idempotency.
- [ ] Messaging integration tests.

### Phase 7 — Portfolio and Additional Storage

- [ ] Portfolio management.
- [ ] Position management.
- [ ] Account balances.
- [ ] Redis integration.
- [ ] MongoDB integration.
- [ ] Read model optimization.

### Phase 8 — Angular Trading Terminal

- [ ] Angular application.
- [ ] Trading dashboard.
- [ ] Order creation.
- [ ] Active orders.
- [ ] Order history.
- [ ] Execution history.
- [ ] Portfolio overview.
- [ ] SignalR integration.
- [ ] Real-time notifications.

### Phase 9 — Production Engineering

- [ ] Serilog integration.
- [ ] OpenTelemetry.
- [ ] Distributed tracing.
- [ ] Health checks.
- [ ] Application metrics.
- [ ] Dockerfiles.
- [ ] Docker Compose.
- [ ] GitHub Actions.
- [ ] Automated integration tests.
- [ ] End-to-end tests.

### Phase 10 — Documentation and Portfolio

- [ ] Architecture documentation.
- [ ] Architecture Decision Records.
- [ ] API documentation.
- [ ] Deployment instructions.
- [ ] Trading terminal screenshots.
- [ ] Demonstration scenarios.
- [ ] Final technical review.
- [ ] MVP v1.0 release.

### Development Overview

```mermaid
flowchart TD
    P1["Phase 1<br/>Domain Layer"]
    P2["Phase 2<br/>Application Layer"]
    P3["Phase 3<br/>Persistence"]
    P4["Phase 4<br/>REST API"]
    P5["Phase 5<br/>FIX and Exchange Simulator"]
    P6["Phase 6<br/>Messaging"]
    P7["Phase 7<br/>Portfolio and Storage"]
    P8["Phase 8<br/>Angular Trading Terminal"]
    P9["Phase 9<br/>Production Engineering"]
    P10["Phase 10<br/>Documentation and MVP Release"]

    P1 --> P2
    P2 --> P3
    P3 --> P4
    P4 --> P5
    P5 --> P6
    P6 --> P7
    P7 --> P8
    P8 --> P9
    P9 --> P10

    style P1 fill:#dcfce7,stroke:#16a34a,color:#166534
    style P2 fill:#fef3c7,stroke:#d97706,color:#92400e
```

Current focus: Phase 2 — Application Layer.
All six initial application use cases are implemented and 184 unit tests passed.
Next milestone: Step 19 — MediatR integration and pipeline behaviors.

---

## Engineering Principles

TradeFlow emphasizes practical engineering principles rather than unnecessary architectural complexity.

### Architecture

- Clean Architecture.
- Domain-Driven Design.
- Separation of concerns.
- Dependency inversion.
- Explicit component boundaries.
- Infrastructure-independent business logic.

### Code Quality

- SOLID principles.
- Meaningful naming conventions.
- Encapsulation.
- Explicit business operations.
- Small and focused components.
- Consistent error handling.
- Automated testing.
- Incremental refactoring.

### Distributed Systems

- Asynchronous communication.
- Event-driven workflows.
- Idempotent processing.
- Explicit transaction boundaries.
- Failure handling.
- Message delivery reliability.
- Concurrency control.
- Observability.

### Financial Systems

- Decimal arithmetic.
- Business invariant protection.
- Controlled state transitions.
- Execution history preservation.
- Financial consistency.
- UTC timestamps.
- Explicit data precision.
- Traceable trading operations.

Architectural patterns and external dependencies are introduced only when justified by actual project requirements.

---

## Project Scope

TradeFlow is an educational and portfolio-oriented electronic trading platform.

It is designed to simulate selected workflows found in professional trading systems.

The project is not intended for live trading, real-money transactions, or direct connectivity to production financial exchanges.

The MVP intentionally excludes advanced capabilities such as:

- High-frequency trading.
- Algorithmic trading strategies.
- Smart order routing.
- Multi-venue execution.
- Real-time market data infrastructure.
- Regulatory reporting.
- Advanced risk engines.
- Trade corrections and reconciliation workflows.
- Complex financial instrument pricing.

These limitations allow the project to focus on core trading workflows, software architecture, reliability, and maintainability.

---

## Author

Developed as an independent software engineering portfolio project focused on .NET, FinTech, electronic trading, and distributed systems.

The project is being developed incrementally, with an emphasis on architecture, automated testing, technical documentation, and production-oriented engineering practices.

---

**TradeFlow — Electronic Trading Platform**

Built with .NET, designed for consistency, reliability, and extensibility.
