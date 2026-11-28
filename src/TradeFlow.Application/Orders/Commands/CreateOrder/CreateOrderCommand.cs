using System;
using System.Collections.Generic;
using System.Text;
using TradeFlow.Domain.Enums;

namespace TradeFlow.Application.Orders.Commands.CreateOrder
{
    // Represents a request to create a new trading order.
    public sealed record CreateOrderCommand(
        string Symbol,
        OrderSide Side,
        OrderType Type,
        decimal Quantity,
        decimal? LimitPrice = null);
}
