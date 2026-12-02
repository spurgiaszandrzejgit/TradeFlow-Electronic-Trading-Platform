
using System.Diagnostics;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;
using TradeFlow.Application.Exceptions;

namespace TradeFlow.Application.Common.Behaviors
{
    /// <summary>
    /// Provides centralized logging and execution time
    /// measurement for application requests.
    /// </summary>
    public sealed class LoggingBehavior<TRequest, TResponse>
        : IPipelineBehavior<TRequest, TResponse>
        where TRequest : notnull
    {
        private readonly ILogger<
            LoggingBehavior<TRequest, TResponse>> _logger;

        public LoggingBehavior(
            ILogger<LoggingBehavior<TRequest, TResponse>> logger)
        {
            ArgumentNullException.ThrowIfNull(logger);

            _logger = logger;
        }

        public async Task<TResponse> Handle(
            TRequest request,
            RequestHandlerDelegate<TResponse> next,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(request);
            ArgumentNullException.ThrowIfNull(next);

            var requestName = typeof(TRequest).Name;

            var stopwatch = Stopwatch.StartNew();

            _logger.LogDebug(
                "Request {RequestName} started.",
                requestName);

            try
            {
                cancellationToken.ThrowIfCancellationRequested();

                var response = await next(cancellationToken);

                stopwatch.Stop();

                _logger.LogInformation(
                    "Request {RequestName} completed in {ElapsedMs} ms.",
                    requestName,
                    stopwatch.ElapsedMilliseconds);

                return response;
            }
            catch (OperationCanceledException)
                when (cancellationToken.IsCancellationRequested)
            {
                stopwatch.Stop();

                _logger.LogDebug(
                    "Request {RequestName} cancelled after {ElapsedMs} ms.",
                    requestName,
                    stopwatch.ElapsedMilliseconds);

                throw;
            }
            catch (ValidationException exception)
            {
                stopwatch.Stop();

                _logger.LogWarning(
                    "Request {RequestName} failed validation after " +
                    "{ElapsedMs} ms with {ErrorCount} validation errors.",
                    requestName,
                    stopwatch.ElapsedMilliseconds,
                    exception.Errors.Count());

                throw;
            }
            catch (OrderNotFoundException)
            {
                stopwatch.Stop();

                _logger.LogWarning(
                    "Request {RequestName} failed because the order " +
                    "was not found. Elapsed time: {ElapsedMs} ms.",
                    requestName,
                    stopwatch.ElapsedMilliseconds);

                throw;
            }
            catch (Exception exception)
            {
                stopwatch.Stop();

                _logger.LogError(
                    "Request {RequestName} failed after {ElapsedMs} ms. " +
                    "Exception type: {ExceptionType}.",
                    requestName,
                    stopwatch.ElapsedMilliseconds,
                    exception.GetType().Name);

                throw;
            }
        }
    }
}
