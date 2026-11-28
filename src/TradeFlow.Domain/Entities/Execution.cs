using System;

namespace TradeFlow.Domain.Entities
{
    public sealed class Execution
    {
        // Unique internal identifier of the execution.
        public Guid Id { get; private set; }

        // Identifier of the associated order.
        public Guid OrderId { get; private set; }

        // Execution identifier provided by the external trading system.
        public string ExternalExecutionId { get; private set; }

        // Quantity executed in this individual fill.
        public decimal Quantity { get; private set; }

        // Execution price per unit of the financial instrument.
        public decimal Price { get; private set; }

        // Date and time when the execution occurred, in UTC.
        public DateTimeOffset ExecutedAt { get; private set; }

        // Total monetary value of the execution, excluding fees.
        public decimal NotionalValue => Quantity * Price;

        private Execution(
            Guid orderId,
            string externalExecutionId,
            decimal quantity,
            decimal price,
            DateTimeOffset executedAt)
        {
            Id = Guid.NewGuid();
            OrderId = orderId;
            ExternalExecutionId = externalExecutionId;
            Quantity = quantity;
            Price = price;
            ExecutedAt = executedAt.ToUniversalTime();
        }

        public static Execution Create(
            Guid orderId,
            string externalExecutionId,
            decimal quantity,
            decimal price,
            DateTimeOffset executedAt)
        {
            if (orderId == Guid.Empty)
            {
                throw new ArgumentException(
                    "Order identifier is required.",
                    nameof(orderId));
            }

            if (string.IsNullOrWhiteSpace(externalExecutionId))
            {
                throw new ArgumentException(
                    "External execution identifier is required.",
                    nameof(externalExecutionId));
            }

            if (quantity <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(quantity),
                    "Execution quantity must be positive.");
            }

            if (price <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(price),
                    "Execution price must be positive.");
            }

            if (executedAt == default)
            {
                throw new ArgumentException(
                    "Execution timestamp is required.",
                    nameof(executedAt));
            }

            return new Execution(
                orderId,
                externalExecutionId,
                quantity,
                price,
                executedAt);
        }
    }
}
