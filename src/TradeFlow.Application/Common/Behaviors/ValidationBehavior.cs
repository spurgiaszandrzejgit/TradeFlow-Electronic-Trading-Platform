
using FluentValidation;
using FluentValidation.Results;
using MediatR;

namespace TradeFlow.Application.Common.Behaviors
{
    /// <summary>
    /// Validates incoming requests before executing their handlers.
    /// </summary>
    public sealed class ValidationBehavior<TRequest, TResponse>
        : IPipelineBehavior<TRequest, TResponse>
        where TRequest : notnull
    {
        private readonly IEnumerable<IValidator<TRequest>> _validators;

        public ValidationBehavior(
            IEnumerable<IValidator<TRequest>> validators)
        {
            ArgumentNullException.ThrowIfNull(validators);

            _validators = validators;
        }

        public async Task<TResponse> Handle(
            TRequest request,
            RequestHandlerDelegate<TResponse> next,
            CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(request);
            ArgumentNullException.ThrowIfNull(next);

            cancellationToken.ThrowIfCancellationRequested();

            var failures = new List<ValidationFailure>();

            foreach (var validator in _validators)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var result = await validator.ValidateAsync(
                    request,
                    cancellationToken);

                failures.AddRange(result.Errors);
            }

            cancellationToken.ThrowIfCancellationRequested();

            if (failures.Count > 0)
            {
                throw new ValidationException(failures);
            }

            return await next(cancellationToken);
        }
    }
}
