
using Microsoft.Extensions.Logging;
using TradeFlow.Application.Common.Behaviors;
using TradeFlow.Application.Common.Models;
using TradeFlow.Application.Exceptions;
using TradeFlow.Application.Orders.Commands.CreateOrder;
using TradeFlow.Application.Orders.DTOs;
using TradeFlow.Application.Orders.Queries.GetOrder;
using TradeFlow.Application.Orders.Queries.GetOrders;
using TradeFlow.Domain.Entities;
using TradeFlow.Domain.Enums;

namespace TradeFlow.Application.Tests.Integration
{
    public sealed class PipelineResilienceTests
    {
        [Fact]
        public async Task Send_CreateOrder_PropagatesCancellationToken()
        {
            using var context = new ApplicationTestContext();

            using var cancellationSource =
                new CancellationTokenSource();

            await context.Sender.Send(
                CreateValidCommand(),
                cancellationSource.Token);

            Assert.Equal(
                cancellationSource.Token,
                context.OrderRepository.LastCancellationToken);

            Assert.Equal(
                cancellationSource.Token,
                context.UnitOfWork.LastCancellationToken);

            Assert.Equal(
                1,
                context.OrderRepository.AddCallCount);

            Assert.Equal(
                1,
                context.UnitOfWork.SaveChangesCallCount);
        }

        [Fact]
        public async Task Send_GetOrder_PropagatesCancellationToken()
        {
            using var context = new ApplicationTestContext();

            using var cancellationSource =
                new CancellationTokenSource();

            var order = Order.Create(
                "AAPL",
                OrderSide.Buy,
                OrderType.Limit,
                100m,
                150m);

            context.OrderRepository.Seed(order);

            await context.Sender.Send(
                new GetOrderQuery(order.Id),
                cancellationSource.Token);

            Assert.Equal(
                cancellationSource.Token,
                context.OrderRepository.LastGetByIdCancellationToken);

            Assert.Equal(
                1,
                context.OrderRepository.GetByIdCallCount);
        }

        [Fact]
        public async Task Send_GetOrders_PropagatesCancellationToken()
        {
            using var context = new ApplicationTestContext();

            using var cancellationSource =
                new CancellationTokenSource();

            await context.Sender.Send(
                new GetOrdersQuery(),
                cancellationSource.Token);

            Assert.Equal(
                cancellationSource.Token,
                context.OrderReadRepository.LastCancellationToken);

            Assert.Equal(
                1,
                context.OrderReadRepository.SearchCallCount);
        }

        [Fact]
        public async Task Send_PreCancelledCommand_DoesNotAccessPersistence()
        {
            using var context = new ApplicationTestContext();

            using var cancellationSource =
                new CancellationTokenSource();

            cancellationSource.Cancel();

            var logger = context.GetLogger<
                LoggingBehavior<CreateOrderCommand, Guid>>();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => context.Sender.Send(
                    CreateValidCommand(),
                    cancellationSource.Token));

            Assert.Equal(
                0,
                context.OrderRepository.AddCallCount);

            Assert.Equal(
                0,
                context.UnitOfWork.SaveChangesCallCount);

            Assert.Empty(context.OrderRepository.Orders);

            Assert.Contains(
                logger.Entries,
                entry => entry.Level == LogLevel.Debug &&
                         entry.Message.Contains("cancelled"));

            Assert.DoesNotContain(
                logger.Entries,
                entry => entry.Level == LogLevel.Error ||
                         entry.Level == LogLevel.Information);
        }

        [Fact]
        public async Task Send_PreCancelledQuery_DoesNotAccessPersistence()
        {
            using var context = new ApplicationTestContext();

            using var cancellationSource =
                new CancellationTokenSource();

            cancellationSource.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => context.Sender.Send(
                    new GetOrdersQuery(),
                    cancellationSource.Token));

            Assert.Equal(
                0,
                context.OrderReadRepository.SearchCallCount);

            Assert.Equal(
                0,
                context.UnitOfWork.SaveChangesCallCount);
        }

        [Fact]
        public async Task Send_CancellationDuringSave_PropagatesCancellation()
        {
            using var context = new ApplicationTestContext();

            using var cancellationSource =
                new CancellationTokenSource();

            var logger = context.GetLogger<
                LoggingBehavior<CreateOrderCommand, Guid>>();

            context.UnitOfWork.OnSaveChanges = () =>
            {
                cancellationSource.Cancel();

                cancellationSource.Token
                    .ThrowIfCancellationRequested();
            };

            var exception =
                await Assert.ThrowsAnyAsync<OperationCanceledException>(
                    () => context.Sender.Send(
                        CreateValidCommand(),
                        cancellationSource.Token));

            Assert.Equal(
                cancellationSource.Token,
                exception.CancellationToken);

            Assert.Equal(
                1,
                context.OrderRepository.AddCallCount);

            Assert.Equal(
                1,
                context.UnitOfWork.SaveChangesCallCount);

            Assert.Contains(
                logger.Entries,
                entry => entry.Level == LogLevel.Debug &&
                         entry.Message.Contains("cancelled"));

            Assert.DoesNotContain(
                logger.Entries,
                entry => entry.Level == LogLevel.Error ||
                         entry.Level == LogLevel.Information);
        }

        [Fact]
        public async Task Send_RepositoryThrows_PropagatesOriginalException()
        {
            using var context = new ApplicationTestContext();

            var expectedException =
                new InvalidOperationException(
                    "Repository operation failed.");

            context.OrderRepository.AddException =
                expectedException;

            var logger = context.GetLogger<
                LoggingBehavior<CreateOrderCommand, Guid>>();

            var actualException =
                await Assert.ThrowsAsync<InvalidOperationException>(
                    () => context.Sender.Send(
                        CreateValidCommand()));

            Assert.Same(
                expectedException,
                actualException);

            Assert.Equal(
                1,
                context.OrderRepository.AddCallCount);

            Assert.Equal(
                0,
                context.UnitOfWork.SaveChangesCallCount);

            Assert.Empty(context.OrderRepository.Orders);

            var error = Assert.Single(
                logger.Entries.Where(
                    entry => entry.Level == LogLevel.Error));

            Assert.Equal(
                nameof(InvalidOperationException),
                error.Properties["ExceptionType"]);

            Assert.DoesNotContain(
                logger.Entries,
                entry => entry.Level == LogLevel.Information);
        }

        [Fact]
        public async Task Send_UnitOfWorkThrows_PropagatesOriginalException()
        {
            using var context = new ApplicationTestContext();

            var expectedException =
                new InvalidOperationException(
                    "SaveChanges operation failed.");

            context.UnitOfWork.SaveException =
                expectedException;

            var logger = context.GetLogger<
                LoggingBehavior<CreateOrderCommand, Guid>>();

            var actualException =
                await Assert.ThrowsAsync<InvalidOperationException>(
                    () => context.Sender.Send(
                        CreateValidCommand()));

            Assert.Same(
                expectedException,
                actualException);

            Assert.Equal(
                1,
                context.OrderRepository.AddCallCount);

            Assert.Equal(
                1,
                context.UnitOfWork.SaveChangesCallCount);

            Assert.Single(
                logger.Entries.Where(
                    entry => entry.Level == LogLevel.Error));

            Assert.DoesNotContain(
                logger.Entries,
                entry => entry.Level == LogLevel.Information);
        }

        [Fact]
        public async Task Send_ReadRepositoryThrows_PropagatesOriginalException()
        {
            using var context = new ApplicationTestContext();

            var expectedException =
                new InvalidOperationException(
                    "Search operation failed.");

            context.OrderReadRepository.SearchException =
                expectedException;

            var logger = context.GetLogger<
                LoggingBehavior<
                    GetOrdersQuery,
                    PagedResult<OrderSummaryDto>>>();

            var actualException =
                await Assert.ThrowsAsync<InvalidOperationException>(
                    () => context.Sender.Send(
                        new GetOrdersQuery()));

            Assert.Same(
                expectedException,
                actualException);

            Assert.Equal(
                1,
                context.OrderReadRepository.SearchCallCount);

            Assert.Equal(
                0,
                context.UnitOfWork.SaveChangesCallCount);

            Assert.Single(
                logger.Entries.Where(
                    entry => entry.Level == LogLevel.Error));

            Assert.DoesNotContain(
                logger.Entries,
                entry => entry.Level == LogLevel.Information);
        }

        [Fact]
        public async Task Send_OrderNotFound_LogsWarning()
        {
            using var context = new ApplicationTestContext();

            var orderId = Guid.NewGuid();

            var logger = context.GetLogger<
                LoggingBehavior<GetOrderQuery, OrderDto>>();

            var exception =
                await Assert.ThrowsAsync<OrderNotFoundException>(
                    () => context.Sender.Send(
                        new GetOrderQuery(orderId)));

            Assert.Equal(
                orderId,
                exception.OrderId);

            var warning = Assert.Single(
                logger.Entries.Where(
                    entry => entry.Level == LogLevel.Warning));

            Assert.Contains(
                "was not found",
                warning.Message);

            Assert.DoesNotContain(
                orderId.ToString(),
                warning.Message);

            Assert.DoesNotContain(
                logger.Entries,
                entry => entry.Level == LogLevel.Error ||
                         entry.Level == LogLevel.Information);
        }

        private static CreateOrderCommand CreateValidCommand()
        {
            return new CreateOrderCommand(
                "AAPL",
                OrderSide.Buy,
                OrderType.Limit,
                100m,
                150m);
        }
    }
}
