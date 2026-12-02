
using FluentValidation.TestHelper;
using TradeFlow.Application.Common.Enums;
using TradeFlow.Application.Orders.Queries.GetOrders;
using TradeFlow.Domain.Enums;

namespace TradeFlow.Application.Tests.Orders.Validators
{
    public sealed class GetOrdersQueryValidatorTests
    {
        private readonly GetOrdersQueryValidator _validator = new();

        [Fact]
        public void Validate_DefaultQuery_HasNoValidationErrors()
        {
            var query = new GetOrdersQuery();

            var result = _validator.TestValidate(query);

            result.ShouldNotHaveAnyValidationErrors();
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Validate_InvalidPageNumber_HasValidationError(
            int pageNumber)
        {
            var query = new GetOrdersQuery(
                PageNumber: pageNumber);

            var result = _validator.TestValidate(query);

            result.ShouldHaveValidationErrorFor(x => x.PageNumber)
                .WithErrorMessage(
                    "Page number must be greater than zero.")
                .Only();
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(101)]
        public void Validate_InvalidPageSize_HasValidationError(
            int pageSize)
        {
            var query = new GetOrdersQuery(
                PageSize: pageSize);

            var result = _validator.TestValidate(query);

            result.ShouldHaveValidationErrorFor(x => x.PageSize)
                .WithErrorMessage(
                    "Page size must be between 1 and 100.")
                .Only();
        }

        [Theory]
        [InlineData(1)]
        [InlineData(100)]
        public void Validate_PageSizeBoundary_HasNoValidationErrors(
            int pageSize)
        {
            var query = new GetOrdersQuery(
                PageSize: pageSize);

            var result = _validator.TestValidate(query);

            result.ShouldNotHaveAnyValidationErrors();
        }

        [Fact]
        public void Validate_MaximumSupportedOffset_HasNoValidationErrors()
        {
            var query = new GetOrdersQuery(
                PageNumber: 306783379,
                PageSize: 7);

            var result = _validator.TestValidate(query);

            result.ShouldNotHaveAnyValidationErrors();
        }

        [Fact]
        public void Validate_OffsetOverflow_HasValidationError()
        {
            var query = new GetOrdersQuery(
                PageNumber: int.MaxValue,
                PageSize: 100);

            var result = _validator.TestValidate(query);

            result.ShouldHaveValidationErrorFor(x => x.PageNumber)
                .WithErrorMessage(
                    "The requested page offset is too large.")
                .Only();
        }

        [Fact]
        public void Validate_NullFilters_HasNoValidationErrors()
        {
            var query = new GetOrdersQuery(
                Symbol: null,
                Status: null,
                Side: null,
                Type: null);

            var result = _validator.TestValidate(query);

            result.ShouldNotHaveAnyValidationErrors();
        }

        [Fact]
        public void Validate_ValidCombinedFilters_HasNoValidationErrors()
        {
            var query = new GetOrdersQuery(
                PageNumber: 2,
                PageSize: 20,
                Symbol: "AAPL",
                Status: OrderStatus.Submitted,
                Side: OrderSide.Buy,
                Type: OrderType.Limit,
                SortDirection: SortDirection.Ascending);

            var result = _validator.TestValidate(query);

            result.ShouldNotHaveAnyValidationErrors();
        }

        [Fact]
        public void Validate_InvalidStatus_HasValidationError()
        {
            var query = new GetOrdersQuery(
                Status: (OrderStatus)999);

            var result = _validator.TestValidate(query);

            result.ShouldHaveValidationErrorFor(x => x.Status)
                .WithErrorMessage("Order status is invalid.")
                .Only();
        }

        [Fact]
        public void Validate_InvalidSide_HasValidationError()
        {
            var query = new GetOrdersQuery(
                Side: (OrderSide)999);

            var result = _validator.TestValidate(query);

            result.ShouldHaveValidationErrorFor(x => x.Side)
                .WithErrorMessage("Order side is invalid.")
                .Only();
        }

        [Fact]
        public void Validate_InvalidType_HasValidationError()
        {
            var query = new GetOrdersQuery(
                Type: (OrderType)999);

            var result = _validator.TestValidate(query);

            result.ShouldHaveValidationErrorFor(x => x.Type)
                .WithErrorMessage("Order type is invalid.")
                .Only();
        }

        [Fact]
        public void Validate_InvalidSortDirection_HasValidationError()
        {
            var query = new GetOrdersQuery(
                SortDirection: (SortDirection)999);

            var result = _validator.TestValidate(query);

            result.ShouldHaveValidationErrorFor(x => x.SortDirection)
                .WithErrorMessage("Sort direction is invalid.")
                .Only();
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("AAPL")]
        [InlineData(" aapl ")]
        public void Validate_OptionalSymbol_HasNoValidationErrors(
            string? symbol)
        {
            var query = new GetOrdersQuery(
                Symbol: symbol);

            var result = _validator.TestValidate(query);

            result.ShouldNotHaveAnyValidationErrors();

            Assert.Equal(symbol, query.Symbol);
        }

        [Fact]
        public void Validate_InvalidPagination_HasMultipleValidationErrors()
        {
            var query = new GetOrdersQuery(
                PageNumber: 0,
                PageSize: 0);

            var result = _validator.TestValidate(query);

            result.ShouldHaveValidationErrorFor(x => x.PageNumber);
            result.ShouldHaveValidationErrorFor(x => x.PageSize);

            Assert.Equal(2, result.Errors.Count);
        }

        [Fact]
        public void Validate_InvalidPageSize_SkipsOffsetValidation()
        {
            var query = new GetOrdersQuery(
                PageNumber: int.MaxValue,
                PageSize: 101);

            var result = _validator.TestValidate(query);

            result.ShouldHaveValidationErrorFor(x => x.PageSize)
                .WithErrorMessage(
                    "Page size must be between 1 and 100.")
                .Only();

            result.ShouldNotHaveValidationErrorFor(x => x.PageNumber);
        }
    }
}
