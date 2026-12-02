
using FluentValidation;
using TradeFlow.Application.Common.Behaviors;
using Xunit;

namespace TradeFlow.Application.Tests.Common.Behaviors
{
    public sealed class ValidationBehaviorTests
    {
        private sealed record TestRequest(
            string Symbol,
            decimal Quantity);

        private readonly TestRequest _validRequest =
            new("AAPL", 100m);

        [Fact]
        public async Task Handle_NoValidators_ReturnsResponse()
        {
            var behavior = CreateBehavior();

            var response = await behavior.Handle(
                _validRequest,
                _ => Task.FromResult("Success"),
                CancellationToken.None);

            Assert.Equal("Success", response);
        }

        [Fact]
        public async Task Handle_ValidRequest_InvokesNextOnce()
        {
            var behavior = CreateBehavior(
                CreateSymbolValidator());

            var callCount = 0;

            var response = await behavior.Handle(
                _validRequest,
                _ =>
                {
                    callCount++;

                    return Task.FromResult("Success");
                },
                CancellationToken.None);

            Assert.Equal("Success", response);
            Assert.Equal(1, callCount);
        }

        [Fact]
        public async Task Handle_InvalidRequest_ThrowsValidationException()
        {
            var behavior = CreateBehavior(
                CreateSymbolValidator());

            var request = _validRequest with
            {
                Symbol = string.Empty
            };

            var exception =
                await Assert.ThrowsAsync<ValidationException>(
                    () => behavior.Handle(
                        request,
                        _ => Task.FromResult("Success"),
                        CancellationToken.None));

            var failure = Assert.Single(exception.Errors);

            Assert.Equal(
                nameof(TestRequest.Symbol),
                failure.PropertyName);

            Assert.Equal(
                "Symbol is required.",
                failure.ErrorMessage);
        }

        [Fact]
        public async Task Handle_InvalidRequest_DoesNotInvokeNext()
        {
            var behavior = CreateBehavior(
                CreateQuantityValidator());

            var request = _validRequest with
            {
                Quantity = -100m
            };

            var callCount = 0;

            await Assert.ThrowsAsync<ValidationException>(
                () => behavior.Handle(
                    request,
                    _ =>
                    {
                        callCount++;

                        return Task.FromResult("Success");
                    },
                    CancellationToken.None));

            Assert.Equal(0, callCount);
        }

        [Fact]
        public async Task Handle_MultipleValidators_ExecutesAllValidators()
        {
            var firstCallCount = 0;
            var secondCallCount = 0;

            var firstValidator =
                new InlineValidator<TestRequest>();

            firstValidator.RuleFor(x => x.Symbol)
                .Must(_ =>
                {
                    firstCallCount++;

                    return true;
                });

            var secondValidator =
                new InlineValidator<TestRequest>();

            secondValidator.RuleFor(x => x.Quantity)
                .Must(_ =>
                {
                    secondCallCount++;

                    return true;
                });

            var behavior = CreateBehavior(
                firstValidator,
                secondValidator);

            await behavior.Handle(
                _validRequest,
                _ => Task.FromResult("Success"),
                CancellationToken.None);

            Assert.Equal(1, firstCallCount);
            Assert.Equal(1, secondCallCount);
        }

        [Fact]
        public async Task Handle_MultipleValidators_AggregatesErrorsWithoutDuplicates()
        {
            var behavior = CreateBehavior(
                CreateSymbolValidator(),
                CreateQuantityValidator());

            var request = new TestRequest(
                string.Empty,
                -100m);

            var exception =
                await Assert.ThrowsAsync<ValidationException>(
                    () => behavior.Handle(
                        request,
                        _ => Task.FromResult("Success"),
                        CancellationToken.None));

            var failures = exception.Errors.ToArray();

            Assert.Equal(2, failures.Length);

            Assert.Single(
                failures.Where(x =>
                    x.PropertyName ==
                    nameof(TestRequest.Symbol)));

            Assert.Single(
                failures.Where(x =>
                    x.PropertyName ==
                    nameof(TestRequest.Quantity)));
        }

        [Fact]
        public async Task Handle_AsyncValidator_AwaitsValidation()
        {
            var validationCompletion =
                new TaskCompletionSource<bool>(
                    TaskCreationOptions.RunContinuationsAsynchronously);

            var validator =
                new InlineValidator<TestRequest>();

            validator.RuleFor(x => x.Symbol)
                .MustAsync(async (_, cancellationToken) =>
                    await validationCompletion.Task
                        .WaitAsync(cancellationToken));

            var behavior = CreateBehavior(validator);

            var callCount = 0;

            var execution = behavior.Handle(
                _validRequest,
                _ =>
                {
                    callCount++;

                    return Task.FromResult("Success");
                },
                CancellationToken.None);

            Assert.False(execution.IsCompleted);
            Assert.Equal(0, callCount);

            validationCompletion.SetResult(true);

            var response = await execution;

            Assert.Equal("Success", response);
            Assert.Equal(1, callCount);
        }

        [Fact]
        public async Task Handle_PreCancelledRequest_DoesNotExecutePipeline()
        {
            using var cancellationSource =
                new CancellationTokenSource();

            cancellationSource.Cancel();

            var validatorCallCount = 0;
            var handlerCallCount = 0;

            var validator =
                new InlineValidator<TestRequest>();

            validator.RuleFor(x => x.Symbol)
                .Must(_ =>
                {
                    validatorCallCount++;

                    return true;
                });

            var behavior = CreateBehavior(validator);

            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => behavior.Handle(
                    _validRequest,
                    _ =>
                    {
                        handlerCallCount++;

                        return Task.FromResult("Success");
                    },
                    cancellationSource.Token));

            Assert.Equal(0, validatorCallCount);
            Assert.Equal(0, handlerCallCount);
        }

        [Fact]
        public async Task Handle_CancellationDuringValidation_StopsPipeline()
        {
            using var cancellationSource =
                new CancellationTokenSource();

            var firstValidator =
                new InlineValidator<TestRequest>();

            firstValidator.RuleFor(x => x.Symbol)
                .MustAsync((_, cancellationToken) =>
                {
                    cancellationSource.Cancel();

                    return Task.FromCanceled<bool>(
                        cancellationToken);
                });

            var secondValidatorCallCount = 0;

            var secondValidator =
                new InlineValidator<TestRequest>();

            secondValidator.RuleFor(x => x.Quantity)
                .Must(_ =>
                {
                    secondValidatorCallCount++;

                    return true;
                });

            var behavior = CreateBehavior(
                firstValidator,
                secondValidator);

            var handlerCallCount = 0;

            await Assert.ThrowsAnyAsync<OperationCanceledException>(
                () => behavior.Handle(
                    _validRequest,
                    _ =>
                    {
                        handlerCallCount++;

                        return Task.FromResult("Success");
                    },
                    cancellationSource.Token));

            Assert.Equal(0, secondValidatorCallCount);
            Assert.Equal(0, handlerCallCount);
        }

        [Fact]
        public async Task Handle_ValidRequest_PropagatesCancellationToken()
        {
            using var cancellationSource =
                new CancellationTokenSource();

            var validator =
                new InlineValidator<TestRequest>();

            validator.RuleFor(x => x.Symbol)
                .MustAsync((_, cancellationToken) =>
                {
                    Assert.Equal(
                        cancellationSource.Token,
                        cancellationToken);

                    return Task.FromResult(true);
                });

            var behavior = CreateBehavior(validator);

            await behavior.Handle(
                _validRequest,
                cancellationToken =>
                {
                    Assert.Equal(
                        cancellationSource.Token,
                        cancellationToken);

                    return Task.FromResult("Success");
                },
                cancellationSource.Token);
        }

        [Fact]
        public async Task Handle_ValidatorThrows_PropagatesOriginalException()
        {
            var exception = new InvalidOperationException(
                "Validator execution failed.");

            var validator =
                new InlineValidator<TestRequest>();

            validator.RuleFor(x => x.Symbol)
                .MustAsync((_, _) =>
                    Task.FromException<bool>(exception));

            var behavior = CreateBehavior(validator);

            var handlerCallCount = 0;

            var actual =
                await Assert.ThrowsAsync<InvalidOperationException>(
                    () => behavior.Handle(
                        _validRequest,
                        _ =>
                        {
                            handlerCallCount++;

                            return Task.FromResult("Success");
                        },
                        CancellationToken.None));

            Assert.Same(exception, actual);
            Assert.Equal(0, handlerCallCount);
        }

        private static ValidationBehavior<TestRequest, string>
            CreateBehavior(
                params IValidator<TestRequest>[] validators)
        {
            return new ValidationBehavior<TestRequest, string>(
                validators);
        }

        private static IValidator<TestRequest>
            CreateSymbolValidator()
        {
            var validator =
                new InlineValidator<TestRequest>();

            validator.RuleFor(x => x.Symbol)
                .NotEmpty()
                .WithMessage("Symbol is required.");

            return validator;
        }

        private static IValidator<TestRequest>
            CreateQuantityValidator()
        {
            var validator =
                new InlineValidator<TestRequest>();

            validator.RuleFor(x => x.Quantity)
                .GreaterThan(0m)
                .WithMessage("Quantity must be positive.");

            return validator;
        }
    }
}
