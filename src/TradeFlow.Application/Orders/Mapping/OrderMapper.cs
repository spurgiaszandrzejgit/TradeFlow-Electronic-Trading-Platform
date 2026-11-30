
using TradeFlow.Application.Orders.DTOs;
using TradeFlow.Domain.Entities;

namespace TradeFlow.Application.Orders.Mapping
{
    /// <summary>
    /// Maps order aggregates to application read models.
    /// </summary>
    internal static class OrderMapper
    {
        public static OrderDto ToDto(Order order)
        {
            ArgumentNullException.ThrowIfNull(order);

            var executions = order.Executions
                .Select(execution => new ExecutionDto(
                    execution.Id,
                    execution.ExternalExecutionId,
                    execution.Quantity,
                    execution.Price,
                    execution.NotionalValue,
                    execution.ExecutedAt))
                .ToList()
                .AsReadOnly();

            return new OrderDto(
                order.Id,
                order.Symbol,
                order.Side,
                order.Type,
                order.Status,
                order.Quantity,
                order.LimitPrice,
                order.FilledQuantity,
                order.RemainingQuantity,
                order.ActiveQuantity,
                order.TotalExecutedValue,
                order.AverageExecutionPrice,
                order.IsTerminal,
                order.CreatedAt,
                executions);
        }
    }
}

