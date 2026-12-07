# ADR 0002 — Let command handlers decide when to save

**Status** Accepted for the Application Layer

## Context

A command can succeed without changing an order. For example, an identical execution can arrive twice. Saving after every successful request would obscure this distinction.

## Decision

Command handlers use `IOrderRepository` for aggregates and call `IUnitOfWork.SaveChangesAsync` when a change needs persistence. [ProcessExecutionHandler](../../src/TradeFlow.Application/Orders/Commands/ProcessExecution/ProcessExecutionHandler.cs) skips the save when the aggregate ignores an identical execution. A conflicting execution fails. Queries never call the unit of work.

## Consequences

Handlers can be tested with fakes, but each write path must explicitly request a save. The pipeline does not retry failed commands. A failed or cancelled save alone cannot establish whether the database committed.

## Deferred to Infrastructure

Verify transaction rollback, concurrency and durable duplicate detection against SQL Server. Before adding message publication, design an atomic write for order changes and outbox records. The current contracts provide no delivery guarantee.
