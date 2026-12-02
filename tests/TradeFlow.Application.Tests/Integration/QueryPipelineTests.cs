
using FluentValidation;
using TradeFlow.Application.Exceptions;
using TradeFlow.Application.Orders.DTOs;
using TradeFlow.Application.Orders.Queries.GetOrder;
using TradeFlow.Application.Orders.Queries.GetOrders;
using TradeFlow.Domain.Entities;
using TradeFlow.Domain.Enums;

namespace TradeFlow.Application.Tests.Integration
{
    public sealed class QueryPipelineTests
    {
        private static readonly DateTimeOffset BaseTime =
            new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

        [Fact]
        public async Task Send_ValidGetOrder_ReturnsOrderDto()
        {
            using var context = new ApplicationTestContext();

            var order = Order.Create(
                "AAPL",
                OrderSide.Buy,
                OrderType.Limit,
                100m,
                150m);

            context.OrderRepository.Seed(order);

            var result = await context.Sender.Send(
                new GetOrderQuery(order.Id));

            Assert.Equal(order.Id, result.Id);
            Assert.Equal(order.Symbol, result.Symbol);
            Assert.Equal(order.Status, result.Status);
            Assert.Equal(order.Quantity, result.Quantity);

            Assert.Equal(
                1,
                context.OrderRepository.GetByIdCallCount);

            Assert.Equal(
                0,
                context.UnitOfWork.SaveChangesCallCount);
        }

        [Fact]
        public async Task Send_InvalidGetOrder_DoesNotAccessRepository()
        {
            using var context = new ApplicationTestContext();

            var query = new GetOrderQuery(Guid.Empty);

            var exception =
                await Assert.ThrowsAsync<ValidationException>(
                    () => context.Sender.Send(query));

            Assert.Contains(
                exception.Errors,
                x => x.PropertyName ==
                    nameof(GetOrderQuery.OrderId));

            Assert.Equal(
                0,
                context.OrderRepository.GetByIdCallCount);

            Assert.Equal(
                0,
                context.UnitOfWork.SaveChangesCallCount);
        }

        [Fact]
        public async Task Send_MissingOrder_ThrowsOrderNotFoundException()
        {
            using var context = new ApplicationTestContext();

            var orderId = Guid.NewGuid();

            var exception =
                await Assert.ThrowsAsync<OrderNotFoundException>(
                    () => context.Sender.Send(
                        new GetOrderQuery(orderId)));

            Assert.Equal(orderId, exception.OrderId);

            Assert.Equal(
                1,
                context.OrderRepository.GetByIdCallCount);

            Assert.Equal(
                0,
                context.UnitOfWork.SaveChangesCallCount);
        }

        [Fact]
        public async Task Send_ValidGetOrders_ReturnsPagedResult()
        {
            using var context = new ApplicationTestContext();

            var firstOrder = CreateOrderSummary("AAPL");
            var secondOrder = CreateOrderSummary("MSFT");

            context.OrderReadRepository.Seed(
                firstOrder,
                secondOrder);

            var result = await context.Sender.Send(
                new GetOrdersQuery(
                    PageNumber: 1,
                    PageSize: 1));

            Assert.Single(result.Items);

            Assert.Equal(2, result.TotalCount);
            Assert.Equal(2, result.TotalPages);
            Assert.Equal(1, result.PageNumber);
            Assert.Equal(1, result.PageSize);

            Assert.True(result.HasNextPage);

            Assert.Equal(
                1,
                context.OrderReadRepository.SearchCallCount);

            Assert.Equal(
                0,
                context.UnitOfWork.SaveChangesCallCount);
        }

        [Fact]
        public async Task Send_InvalidGetOrders_DoesNotAccessRepository()
        {
            using var context = new ApplicationTestContext();

            var query = new GetOrdersQuery(
                PageNumber: 0,
                PageSize: 101);

            var exception =
                await Assert.ThrowsAsync<ValidationException>(
                    () => context.Sender.Send(query));

            Assert.Contains(
                exception.Errors,
                x => x.PropertyName ==
                    nameof(GetOrdersQuery.PageNumber));

            Assert.Contains(
                exception.Errors,
                x => x.PropertyName ==
                    nameof(GetOrdersQuery.PageSize));

            Assert.Equal(
                0,
                context.OrderReadRepository.SearchCallCount);

            Assert.Equal(
                0,
                context.UnitOfWork.SaveChangesCallCount);
        }

        [Fact]
        public async Task Send_GetOrdersWithSymbol_NormalizesSearchCriteria()
        {
            using var context = new ApplicationTestContext();

            context.OrderReadRepository.Seed(
                CreateOrderSummary("AAPL"),
                CreateOrderSummary("MSFT"));

            var result = await context.Sender.Send(
                new GetOrdersQuery(
                    Symbol: " aapl "));

            var order = Assert.Single(result.Items);

            Assert.Equal("AAPL", order.Symbol);

            Assert.NotNull(
                context.OrderReadRepository.LastCriteria);

            Assert.Equal(
                "AAPL",
                context.OrderReadRepository.LastCriteria!.Symbol);

            Assert.Equal(
                1,
                context.OrderReadRepository.SearchCallCount);

            Assert.Equal(
                0,
                context.UnitOfWork.SaveChangesCallCount);
        }

        private static OrderSummaryDto CreateOrderSummary(
            string symbol)
        {
            return new OrderSummaryDto(
                Id: Guid.NewGuid(),
                Symbol: symbol,
                Side: OrderSide.Buy,
                Type: OrderType.Limit,
                Status: OrderStatus.Submitted,
                Quantity: 100m,
                LimitPrice: 150m,
                FilledQuantity: 0m,
                RemainingQuantity: 100m,
                ActiveQuantity: 100m,
                TotalExecutedValue: 0m,
                AverageExecutionPrice: null,
                IsTerminal: false,
                CreatedAt: BaseTime);
        }
    }
}
