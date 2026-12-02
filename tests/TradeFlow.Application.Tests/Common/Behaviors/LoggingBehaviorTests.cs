
using FluentValidation;
using FluentValidation.Results;
using Microsoft.Extensions.Logging;
using TradeFlow.Application.Common.Behaviors;
using TradeFlow.Application.Exceptions;
using TradeFlow.Application.Tests.Fakes;

namespace TradeFlow.Application.Tests.Common.Behaviors
{
    public sealed class LoggingBehaviorTests
    {
        private sealed record TestRequest(string SensitiveData);

        private readonly FakeLogger<
            LoggingBehavior<TestRequest, string>> _logger = new();

        private readonly LoggingBehavior<TestRequest, string>
            _behavior;

        private readonly TestRequest _request =
            new("CONFIDENTIAL-TRADING-DATA");

        public LoggingBehaviorTests()
        {
            _behavior = new LoggingBehavior<TestRequest, string>(
                _logger);
        }

        [Fact]
        public async Task Handle_ValidRequest_ReturnsResponse()
        {
            var response = await _behavior.Handle(
                _request,
                cancellationToken => Task.FromResult("Success"),
                CancellationToken.None);

            Assert.Equal("Success", response);
        }

        [Fact]
        public async Task Handle_ValidRequest_InvokesNextOnce()
        {
            var callCount = 0;

            await _behavior.Handle(
                _request,
                cancellationToken =>   
                {
                    callCount++;

                    return Task.FromResult("Success");
                },
                CancellationToken.None);

            Assert.Equal(1, callCount);
        }

        [Fact]
        public async Task Handle_ValidRequest_LogsStart()
        {
            await _behavior.Handle(
                _request,
                cancellationToken => Task.FromResult("Success"),
                CancellationToken.None);

            var entry = Assert.Single(
                _logger.Entries.Where(
                    x => x.Level == LogLevel.Debug));

            Assert.Equal(
                "Request TestRequest started.",
                entry.Message);
        }

        [Fact]
        public async Task Handle_ValidRequest_LogsCompletion()
        {
            await _behavior.Handle(
                _request,
                cancellationToken => Task.FromResult("Success"),
                CancellationToken.None);

            var entry = Assert.Single(
                _logger.Entries.Where(
                    x => x.Level == LogLevel.Information));

            Assert.Contains("completed", entry.Message);

            Assert.Equal(2, _logger.Entries.Count);
        }

        [Fact]
        public async Task Handle_ValidRequest_LogsStructuredProperties()
        {
            await _behavior.Handle(
                _request,
                cancellationToken => Task.FromResult("Success"),
                CancellationToken.None);

            var entry = Assert.Single(
                _logger.Entries.Where(
                    x => x.Level == LogLevel.Information));

            Assert.Equal(
                nameof(TestRequest),
                entry.Properties["RequestName"]);

            Assert.True(
                entry.Properties.ContainsKey("ElapsedMs"));

            Assert.True(
                entry.Properties.ContainsKey("{OriginalFormat}"));
        }

        [Fact]
        public async Task Handle_ValidRequest_LogsNonNegativeDuration()
        {
            await _behavior.Handle(
                _request,
                cancellationToken => Task.FromResult("Success"),
                CancellationToken.None);

            var entry = Assert.Single(
                _logger.Entries.Where(
                    x => x.Level == LogLevel.Information));

            var elapsedMs = Assert.IsType<long>(
                entry.Properties["ElapsedMs"]);

            Assert.True(elapsedMs >= 0);
        }

        [Fact]
        public async Task Handle_ValidationException_LogsWarning()
        {
            var exception = new ValidationException(
                new[]
                {
                    new ValidationFailure(
                        "Symbol",
                        "Symbol is required.")
                });

            var actual = await Assert.ThrowsAsync<ValidationException>(
                () => _behavior.Handle(
                    _request,
                    cancellationToken => Task.FromException<string>(exception),
                    CancellationToken.None));

            Assert.Same(exception, actual);

            var entry = Assert.Single(
                _logger.Entries.Where(
                    x => x.Level == LogLevel.Warning));

            Assert.Contains("failed validation", entry.Message);

            Assert.DoesNotContain(
                _logger.Entries,
                x => x.Level == LogLevel.Error ||
                     x.Level == LogLevel.Information);
        }

        [Fact]
        public async Task Handle_ValidationException_LogsErrorCount()
        {
            var exception = new ValidationException(
                new[]
                {
                    new ValidationFailure(
                        "Symbol",
                        "Symbol is required."),

                    new ValidationFailure(
                        "Quantity",
                        "Quantity must be positive.")
                });

            await Assert.ThrowsAsync<ValidationException>(
                () => _behavior.Handle(
                    _request,
                    cancellationToken => Task.FromException<string>(exception),
                    CancellationToken.None));

            var entry = Assert.Single(
                _logger.Entries.Where(
                    x => x.Level == LogLevel.Warning));

            Assert.Equal(
                2,
                Assert.IsType<int>(
                    entry.Properties["ErrorCount"]));
        }

        [Fact]
        public async Task Handle_OrderNotFoundException_LogsWarning()
        {
            var exception = new OrderNotFoundException(
                Guid.NewGuid());

            var actual =
                await Assert.ThrowsAsync<OrderNotFoundException>(
                    () => _behavior.Handle(
                        _request,
                        cancellationToken => Task.FromException<string>(exception),
                        CancellationToken.None));

            Assert.Same(exception, actual);

            var entry = Assert.Single(
                _logger.Entries.Where(
                    x => x.Level == LogLevel.Warning));

            Assert.Contains("was not found", entry.Message);

            Assert.DoesNotContain(
                _logger.Entries,
                x => x.Level == LogLevel.Error);
        }

        [Fact]
        public async Task Handle_UnexpectedException_LogsError()
        {
            var exception = new InvalidOperationException(
                "Unexpected failure.");

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => _behavior.Handle(
                    _request,
                    cancellationToken => Task.FromException<string>(exception),
                    CancellationToken.None));

            var entry = Assert.Single(
                _logger.Entries.Where(
                    x => x.Level == LogLevel.Error));

            Assert.Equal(
                nameof(InvalidOperationException),
                entry.Properties["ExceptionType"]);

            Assert.DoesNotContain(
                _logger.Entries,
                x => x.Level == LogLevel.Information);
        }

        [Fact]
        public async Task Handle_UnexpectedException_PreservesOriginalException()
        {
            var exception = new InvalidOperationException(
                "Unexpected failure.");

            var actual =
                await Assert.ThrowsAsync<InvalidOperationException>(
                    () => _behavior.Handle(
                        _request,
                        cancellationToken => Task.FromException<string>(exception),
                        CancellationToken.None));

            Assert.Same(exception, actual);
        }

        [Fact]
        public async Task Handle_PreCancelledRequest_DoesNotInvokeNext()
        {
            using var cancellationSource =
                new CancellationTokenSource();

            cancellationSource.Cancel();

            var callCount = 0;

            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => _behavior.Handle(
                    _request,
                    cancellationToken =>
                    {
                        callCount++;

                        return Task.FromResult("Success");
                    },
                    cancellationSource.Token));

            Assert.Equal(0, callCount);

            Assert.Contains(
                _logger.Entries,
                x => x.Level == LogLevel.Debug &&
                     x.Message.Contains("cancelled"));

            Assert.DoesNotContain(
                _logger.Entries,
                x => x.Level == LogLevel.Error ||
                     x.Level == LogLevel.Information);
        }

        [Fact]
        public async Task Handle_CancellationDuringExecution_LogsDebug()
        {
            using var cancellationSource =
                new CancellationTokenSource();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => _behavior.Handle(
                    _request,
                    cancellationToken =>
                    {
                        Assert.Equal(
                            cancellationSource.Token,
                            cancellationToken);

                        cancellationSource.Cancel();

                        return Task.FromCanceled<string>(
                            cancellationToken);
                    },
                    cancellationSource.Token));

            Assert.Contains(
                _logger.Entries,
                x => x.Level == LogLevel.Debug &&
                     x.Message.Contains("cancelled"));

            Assert.DoesNotContain(
                _logger.Entries,
                x => x.Level == LogLevel.Error ||
                     x.Level == LogLevel.Information);
        }

        [Fact]
        public async Task Handle_UnexpectedCancellation_LogsError()
        {
            var exception = new OperationCanceledException(
                "Unexpected dependency cancellation.");

            await Assert.ThrowsAsync<OperationCanceledException>(
                () => _behavior.Handle(
                    _request,
                    cancellationToken => Task.FromException<string>(exception),
                    CancellationToken.None));

            var entry = Assert.Single(
                _logger.Entries.Where(
                    x => x.Level == LogLevel.Error));

            Assert.Equal(
                nameof(OperationCanceledException),
                entry.Properties["ExceptionType"]);
        }

        [Fact]
        public async Task Handle_SensitiveData_DoesNotExposePayloadOrExceptionDetails()
        {
            const string sensitiveResponse =
                "CONFIDENTIAL-RESPONSE";

            const string sensitiveExceptionMessage =
                "SECRET-DATABASE-CONNECTION-DETAILS";

            await _behavior.Handle(
                _request,
                cancellationToken => Task.FromResult(sensitiveResponse),
                CancellationToken.None);

            var exception = new InvalidOperationException(
                sensitiveExceptionMessage);

            await Assert.ThrowsAsync<InvalidOperationException>(
                () => _behavior.Handle(
                    _request,
                    cancellationToken => Task.FromException<string>(exception),
                    CancellationToken.None));

            var allowedProperties = new[]
            {
                "RequestName",
                "ElapsedMs",
                "ExceptionType",
                "{OriginalFormat}"
            };

            Assert.All(_logger.Entries, entry =>
            {
                Assert.Null(entry.Exception);

                Assert.DoesNotContain(
                    _request.SensitiveData,
                    entry.Message);

                Assert.DoesNotContain(
                    sensitiveResponse,
                    entry.Message);

                Assert.DoesNotContain(
                    sensitiveExceptionMessage,
                    entry.Message);

                Assert.All(entry.Properties, property =>
                {
                    Assert.Contains(
                        property.Key,
                        allowedProperties);

                    var value =
                        property.Value?.ToString() ?? string.Empty;

                    Assert.DoesNotContain(
                        _request.SensitiveData, value);

                    Assert.DoesNotContain(
                        sensitiveResponse, value);

                    Assert.DoesNotContain(
                        sensitiveExceptionMessage, value);
                });
            });
        }
    }
}
