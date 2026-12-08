using System;
using System.Collections.Generic;
using System.Text;

namespace TradeFlow.Application.Executions.Events
{
    public sealed record ExecutionProcessedEvent(
        Guid ExecutionId,
        Guid OrderId,
        string ExternalExecutionId,
        decimal Quantity,
        decimal Price,
        DateTimeOffset ExecutedAt);
}
