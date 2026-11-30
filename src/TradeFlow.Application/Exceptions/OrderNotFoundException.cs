using System;
using System.Collections.Generic;
using System.Text;

namespace TradeFlow.Application.Exceptions
{
    // Represents an attempt to access an order that does not exist.
    public sealed class OrderNotFoundException : Exception
    {
        public Guid OrderId { get; }

        public OrderNotFoundException(Guid orderId)
            : base($"Order with ID '{orderId}' was not found.")
        {
            OrderId = orderId;
        }
    }
}
