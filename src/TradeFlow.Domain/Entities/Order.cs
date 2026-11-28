using System;
using TradeFlow.Domain.Enums;

namespace TradeFlow.Domain.Entities
{
    public sealed class Order
    {
        private readonly List<Execution> _executions = new();

        // Unique internal identifier of the order.
        public Guid Id { get; private set; }

        // Trading symbol of the financial instrument (e.g., AAPL, MSFT).
        public string Symbol { get; private set; } = string.Empty;

        // Direction of the order: Buy or Sell.
        public OrderSide Side { get; private set; }

        // Type of the order: Market or Limit.
        public OrderType Type { get; private set; }

        // Total quantity originally requested by the trader.
        public decimal Quantity { get; private set; }

        // Maximum buy price or minimum sell price for a limit order.
        public decimal? LimitPrice { get; private set; }

        // Current status of the order within its lifecycle.
        public OrderStatus Status { get; private set; }

        // Cumulative quantity executed across all fills.
        public decimal FilledQuantity { get; private set; }

        // Unfilled quantity calculated as the difference between
        // the original quantity and the executed quantity.
        // Does not necessarily represent an active quantity.
        public decimal RemainingQuantity => Quantity - FilledQuantity;

        // Date and time when the order was created, in UTC.
        public DateTimeOffset CreatedAt { get; private set; }

        // Read-only collection of individual order executions.
        public IReadOnlyCollection<Execution> Executions =>
            _executions.AsReadOnly();

        // Total monetary value of all executions, excluding fees.
        public decimal TotalExecutedValue =>
            _executions.Sum(execution => execution.NotionalValue);

        // Weighted average execution price per unit.
        public decimal? AverageExecutionPrice =>
            FilledQuantity == 0
                ? null
                : TotalExecutedValue / FilledQuantity;

        // Indicates whether the order has reached a terminal state.
        public bool IsTerminal =>
            Status is OrderStatus.Filled
                or OrderStatus.Cancelled
                or OrderStatus.Rejected;

        // Unfilled quantity that remains active in the local order lifecycle.
        public decimal ActiveQuantity =>
            IsTerminal ? 0m : RemainingQuantity;

        private Order(string symbol, OrderSide side, OrderType type, decimal quantity, decimal? limitPrice)
        {
            Id = Guid.NewGuid();
            Symbol = symbol;
            Side = side;
            Type = type;
            Quantity = quantity;
            LimitPrice = limitPrice;
            Status = OrderStatus.Pending;
            FilledQuantity = 0;
            CreatedAt = DateTimeOffset.UtcNow;
        }

        public static Order Create(string symbol, OrderSide side, OrderType type, decimal quantity, decimal? limitPrice = null)
        {
            if (string.IsNullOrWhiteSpace(symbol))
                throw new ArgumentException(
                    "Symbol is required.", nameof(symbol));

            if (!Enum.IsDefined(side))
                throw new ArgumentOutOfRangeException(nameof(side));

            if (!Enum.IsDefined(type))
                throw new ArgumentOutOfRangeException(nameof(type));

            if (quantity <= 0)
                throw new ArgumentOutOfRangeException(
                    nameof(quantity), "Quantity must be positive.");

            if (type == OrderType.Limit &&
                (!limitPrice.HasValue || limitPrice.Value <= 0))
            {
                throw new ArgumentException(
                    "Limit orders require a positive limit price.",
                    nameof(limitPrice));
            }

            if (type == OrderType.Market && limitPrice.HasValue)
            {
                throw new ArgumentException(
                    "Market orders must not have a limit price.",
                    nameof(limitPrice));
            }

            return new Order(
                symbol.Trim().ToUpperInvariant(),
                side,
                type,
                quantity,
                limitPrice);
        }

        public void MarkSubmitted()
        {
            if (Status != OrderStatus.Pending)
            {
                throw new InvalidOperationException(
                    $"Cannot submit order in status {Status}.");
            }

            Status = OrderStatus.Submitted;
        }

        // Applies an execution while preserving order consistency.
        public void ApplyExecution(Execution execution)
        {
            ArgumentNullException.ThrowIfNull(execution);

            if (execution.OrderId != Id)
            {
                throw new ArgumentException(
                    "Execution belongs to a different order.",
                    nameof(execution));
            }

            var existingExecution = _executions.FirstOrDefault(
                item => item.ExternalExecutionId ==
                        execution.ExternalExecutionId);

            if (existingExecution is not null)
            {
                if (existingExecution.Quantity != execution.Quantity ||
                    existingExecution.Price != execution.Price ||
                    existingExecution.ExecutedAt != execution.ExecutedAt)
                {
                    throw new InvalidOperationException(
                        "Conflicting execution data for an existing identifier.");
                }

                return;
            }

            if (Status != OrderStatus.Submitted &&
                Status != OrderStatus.PartiallyFilled)
            {
                throw new InvalidOperationException(
                    $"Cannot execute order in status {Status}.");
            }

            if (execution.Quantity > RemainingQuantity)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(execution),
                    "Execution quantity exceeds remaining quantity.");
            }

            ValidateExecutionPrice(execution.Price);

            _executions.Add(execution);

            FilledQuantity += execution.Quantity;

            Status = FilledQuantity == Quantity
                ? OrderStatus.Filled
                : OrderStatus.PartiallyFilled;
        }

        // Cancels the order while preserving any previously executed quantity.
        public void Cancel()
        {
            if (Status != OrderStatus.Pending &&
                Status != OrderStatus.Submitted &&
                Status != OrderStatus.PartiallyFilled)
            {
                throw new InvalidOperationException(
                    $"Cannot cancel order in status {Status}.");
            }

            Status = OrderStatus.Cancelled;
        }

        // Rejects an order that has not received any executions.
        public void Reject()
        {
            if (Status != OrderStatus.Pending &&
                Status != OrderStatus.Submitted)
            {
                throw new InvalidOperationException(
                    $"Cannot reject order in status {Status}.");
            }

            Status = OrderStatus.Rejected;
        }

        // Ensures that the execution price respects the order's limit price.
        private void ValidateExecutionPrice(decimal executionPrice)
        {
            if (Type != OrderType.Limit)
            {
                return;
            }

            if (Side == OrderSide.Buy && executionPrice > LimitPrice!.Value)
            {
                throw new InvalidOperationException(
                    "Buy execution price exceeds the order limit price.");
            }

            if (Side == OrderSide.Sell && executionPrice < LimitPrice!.Value)
            {
                throw new InvalidOperationException(
                    "Sell execution price is below the order limit price.");
            }
        }
    }
}
