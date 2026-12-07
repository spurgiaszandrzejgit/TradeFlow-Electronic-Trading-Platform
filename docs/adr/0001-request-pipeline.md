# ADR 0001 — Run logging before validation in MediatR

**Status** Accepted

## Context

All six order requests need consistent validation and diagnostics. A rejected request never reaches its handler, so logging inside handlers would miss validation failures.

## Decision

Callers dispatch requests through `ISender.Send`. The [application registration](../../src/TradeFlow.Application/DependencyInjection.cs) places `LoggingBehavior` around `ValidationBehavior`. Validators run sequentially. If any rule fails, validation throws before the handler runs. The domain still enforces order invariants.

## Consequences

The outer behavior can time the whole request and log validation failures without recording payloads. Exceptions propagate to the caller. Direct handler calls bypass both behaviors, so [pipeline tests](../../tests/TradeFlow.Application.Tests/Integration/PipelineBehaviorTests.cs) verify the registration and execution order.
