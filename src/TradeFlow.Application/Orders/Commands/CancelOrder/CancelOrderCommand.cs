using System;
using System.Collections.Generic;
using System.Text;

namespace TradeFlow.Application.Orders.Commands.CancelOrder
{
    public sealed record CancelOrderCommand(Guid OrderId);
}
