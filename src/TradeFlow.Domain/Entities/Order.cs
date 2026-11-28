using System;
using TradeFlow.Domain.Enums;

namespace TradeFlow.Domain.Entities
{
    public sealed class Order
    {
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

        public DateTimeOffset CreatedAt { get; private set; }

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

        public void ApplyExecution(decimal executedQuantity)
        {
            if (Status != OrderStatus.Submitted &&
                Status != OrderStatus.PartiallyFilled)
            {
                throw new InvalidOperationException(
                    $"Cannot execute order in status {Status}.");
            }

            if (executedQuantity <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(executedQuantity),
                    "Execution quantity must be positive.");
            }

            if (executedQuantity > RemainingQuantity)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(executedQuantity),
                    "Execution quantity exceeds remaining quantity.");
            }

            FilledQuantity += executedQuantity;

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
    }
}
