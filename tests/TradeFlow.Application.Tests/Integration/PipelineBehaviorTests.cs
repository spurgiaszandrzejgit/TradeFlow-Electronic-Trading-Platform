
using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using TradeFlow.Application.Common.Behaviors;
using TradeFlow.Application.Common.Models;
using TradeFlow.Application.Orders.Commands.CancelOrder;
using TradeFlow.Application.Orders.Commands.CreateOrder;
using TradeFlow.Application.Orders.DTOs;
using TradeFlow.Application.Orders.Queries.GetOrders;
using TradeFlow.Domain.Enums;

namespace TradeFlow.Application.Tests.Integration
{
    public sealed class PipelineBehaviorTests
    {
        [Fact]
        public void Resolve_CommandBehaviors_ReturnsExpectedOrder()
        {
            using var context = new ApplicationTestContext();

            var behaviors = context.Services
                .GetServices<
                    IPipelineBehavior<CreateOrderCommand, Guid>>()
                .ToArray();

            Assert.Collection(
                behaviors,
                behavior => Assert.IsType<
                    LoggingBehavior<CreateOrderCommand, Guid>>(
                        behavior),

                behavior => Assert.IsType<
                    ValidationBehavior<CreateOrderCommand, Guid>>(
                        behavior));
        }

        [Fact]
        public void Resolve_VoidCommandBehaviors_ReturnsExpectedOrder()
        {
            using var context = new ApplicationTestContext();

            var behaviors = context.Services
                .GetServices<
                    IPipelineBehavior<CancelOrderCommand, Unit>>()
                .ToArray();

            Assert.Collection(
                behaviors,
                behavior => Assert.IsType<
                    LoggingBehavior<CancelOrderCommand, Unit>>(
                        behavior),

                behavior => Assert.IsType<
                    ValidationBehavior<CancelOrderCommand, Unit>>(
                        behavior));
        }

        [Fact]
        public void Resolve_QueryBehaviors_ReturnsExpectedOrder()
        {
            using var context = new ApplicationTestContext();

            var behaviors = context.Services
                .GetServices<
                    IPipelineBehavior<
                        GetOrdersQuery,
                        PagedResult<OrderSummaryDto>>>()
                .ToArray();

            Assert.Collection(
                behaviors,
                behavior => Assert.IsType<
                    LoggingBehavior<
                        GetOrdersQuery,
                        PagedResult<OrderSummaryDto>>>(
                            behavior),

                behavior => Assert.IsType<
                    ValidationBehavior<
                        GetOrdersQuery,
                        PagedResult<OrderSummaryDto>>>(
                            behavior));
        }

        [Fact]
        public async Task Send_ValidRequest_LogsBeforeAndAfterPersistence()
        {
            using var context = new ApplicationTestContext();

            var logger = context.GetLogger<
                LoggingBehavior<CreateOrderCommand, Guid>>();

            var saveChangesObserved = false;

            context.UnitOfWork.OnSaveChanges = () =>
            {
                saveChangesObserved = true;

                var entry = Assert.Single(logger.Entries);

                Assert.Equal(LogLevel.Debug, entry.Level);

                Assert.Contains("started", entry.Message);
            };

            await context.Sender.Send(CreateValidCommand());

            Assert.True(saveChangesObserved);

            Assert.Collection(
                logger.Entries,
                entry =>
                {
                    Assert.Equal(LogLevel.Debug, entry.Level);

                    Assert.Contains("started", entry.Message);
                },
                entry =>
                {
                    Assert.Equal(
                        LogLevel.Information,
                        entry.Level);

                    Assert.Contains(
                        "completed",
                        entry.Message);
                });
        }

        [Fact]
        public async Task Send_InvalidRequest_LogsValidationFailure()
        {
            using var context = new ApplicationTestContext();

            var logger = context.GetLogger<
                LoggingBehavior<CreateOrderCommand, Guid>>();

            var command = CreateValidCommand() with
            {
                Quantity = -100m
            };

            await Assert.ThrowsAsync<ValidationException>(
                () => context.Sender.Send(command));

            Assert.Collection(
                logger.Entries,
                entry =>
                {
                    Assert.Equal(LogLevel.Debug, entry.Level);

                    Assert.Contains("started", entry.Message);
                },
                entry =>
                {
                    Assert.Equal(LogLevel.Warning, entry.Level);

                    Assert.Contains(
                        "failed validation",
                        entry.Message);

                    Assert.Equal(
                        1,
                        Assert.IsType<int>(
                            entry.Properties["ErrorCount"]));
                });

            Assert.Equal(
                0,
                context.OrderRepository.AddCallCount);

            Assert.Equal(
                0,
                context.UnitOfWork.SaveChangesCallCount);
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
