
using FluentValidation;
using TradeFlow.Application.Orders.Commands.CancelOrder;
using TradeFlow.Application.Orders.Commands.CreateOrder;
using TradeFlow.Application.Orders.Commands.ProcessExecution;
using TradeFlow.Application.Orders.Commands.SubmitOrder;
using TradeFlow.Domain.Entities;
using TradeFlow.Domain.Enums;

namespace TradeFlow.Application.Tests.Integration
{
    public sealed class CommandPipelineTests
    {
        private static readonly DateTimeOffset BaseTime =
            new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

        [Fact]
        public async Task Send_ValidCreateOrder_CreatesAndSavesOrder()
        {
            using var context = new ApplicationTestContext();

            var command = CreateValidCommand();

            var orderId = await context.Sender.Send(command);

            Assert.NotEqual(Guid.Empty, orderId);

            var order = Assert.Single(
                context.OrderRepository.Orders);

            Assert.Equal(orderId, order.Id);
            Assert.Equal("AAPL", order.Symbol);
            Assert.Equal(OrderStatus.Pending, order.Status);
            Assert.Equal(100m, order.Quantity);

            Assert.Equal(
                1,
                context.OrderRepository.AddCallCount);

            Assert.Equal(
                1,
                context.UnitOfWork.SaveChangesCallCount);
        }

        [Fact]
        public async Task Send_InvalidCreateOrder_DoesNotAccessPersistence()
        {
            using var context = new ApplicationTestContext();

            var command = CreateValidCommand() with
            {
                Quantity = -100m
            };

            var exception =
                await Assert.ThrowsAsync<ValidationException>(
                    () => context.Sender.Send(command));

            Assert.Contains(
                exception.Errors,
                x => x.PropertyName ==
                    nameof(CreateOrderCommand.Quantity));

            Assert.Empty(context.OrderRepository.Orders);

            AssertNoPersistenceCalls(context);
        }

        [Fact]
        public async Task Send_ValidCancelOrder_CancelsAndSavesOrder()
        {
            using var context = new ApplicationTestContext();

            var order = CreatePendingOrder();

            context.OrderRepository.Seed(order);

            await context.Sender.Send(
                new CancelOrderCommand(order.Id));

            Assert.Equal(
                OrderStatus.Cancelled,
                order.Status);

            Assert.Equal(
                1,
                context.OrderRepository.GetByIdCallCount);

            Assert.Equal(
                1,
                context.UnitOfWork.SaveChangesCallCount);
        }

        [Fact]
        public async Task Send_InvalidCancelOrder_DoesNotAccessPersistence()
        {
            using var context = new ApplicationTestContext();

            var command = new CancelOrderCommand(Guid.Empty);

            var exception =
                await Assert.ThrowsAsync<ValidationException>(
                    () => context.Sender.Send(command));

            Assert.Contains(
                exception.Errors,
                x => x.PropertyName ==
                    nameof(CancelOrderCommand.OrderId));

            AssertNoPersistenceCalls(context);
        }

        [Fact]
        public async Task Send_ValidSubmitOrder_SubmitsAndSavesOrder()
        {
            using var context = new ApplicationTestContext();

            var order = CreatePendingOrder();

            context.OrderRepository.Seed(order);

            await context.Sender.Send(
                new SubmitOrderCommand(order.Id));

            Assert.Equal(
                OrderStatus.Submitted,
                order.Status);

            Assert.Equal(
                1,
                context.OrderRepository.GetByIdCallCount);

            Assert.Equal(
                1,
                context.UnitOfWork.SaveChangesCallCount);
        }

        [Fact]
        public async Task Send_InvalidSubmitOrder_DoesNotAccessPersistence()
        {
            using var context = new ApplicationTestContext();

            var command = new SubmitOrderCommand(Guid.Empty);

            var exception =
                await Assert.ThrowsAsync<ValidationException>(
                    () => context.Sender.Send(command));

            Assert.Contains(
                exception.Errors,
                x => x.PropertyName ==
                    nameof(SubmitOrderCommand.OrderId));

            AssertNoPersistenceCalls(context);
        }

        [Fact]
        public async Task Send_ValidProcessExecution_AppliesAndSavesExecution()
        {
            using var context = new ApplicationTestContext();

            var order = CreatePendingOrder();

            order.MarkSubmitted();

            context.OrderRepository.Seed(order);

            var command = new ProcessExecutionCommand(
                order.Id,
                "EXEC-001",
                40m,
                150m,
                BaseTime);

            await context.Sender.Send(command);

            Assert.Equal(
                OrderStatus.PartiallyFilled,
                order.Status);

            Assert.Equal(40m, order.FilledQuantity);
            Assert.Equal(60m, order.RemainingQuantity);

            Assert.Single(order.Executions);

            Assert.Equal(
                1,
                context.OrderRepository.GetByIdCallCount);

            Assert.Equal(
                1,
                context.UnitOfWork.SaveChangesCallCount);
        }

        [Fact]
        public async Task Send_InvalidProcessExecution_DoesNotAccessPersistence()
        {
            using var context = new ApplicationTestContext();

            var order = CreatePendingOrder();

            order.MarkSubmitted();

            context.OrderRepository.Seed(order);

            var command = new ProcessExecutionCommand(
                order.Id,
                "EXEC-001",
                -40m,
                150m,
                BaseTime);

            var exception =
                await Assert.ThrowsAsync<ValidationException>(
                    () => context.Sender.Send(command));

            Assert.Contains(
                exception.Errors,
                x => x.PropertyName ==
                    nameof(ProcessExecutionCommand.Quantity));

            Assert.Equal(
                OrderStatus.Submitted,
                order.Status);

            Assert.Equal(0m, order.FilledQuantity);

            Assert.Empty(order.Executions);

            AssertNoPersistenceCalls(context);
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

        private static Order CreatePendingOrder()
        {
            return Order.Create(
                "AAPL",
                OrderSide.Buy,
                OrderType.Limit,
                100m,
                150m);
        }

        private static void AssertNoPersistenceCalls(
            ApplicationTestContext context)
        {
            Assert.Equal(
                0,
                context.OrderRepository.AddCallCount);

            Assert.Equal(
                0,
                context.OrderRepository.GetByIdCallCount);

            Assert.Equal(
                0,
                context.OrderReadRepository.SearchCallCount);

            Assert.Equal(
                0,
                context.UnitOfWork.SaveChangesCallCount);
        }
    }
}
