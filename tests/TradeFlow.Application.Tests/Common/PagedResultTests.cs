
using TradeFlow.Application.Common.Models;

namespace TradeFlow.Application.Tests.Common
{
    public sealed class PagedResultTests
    {
        [Fact]
        public void Constructor_ValidArguments_InitializesProperties()
        {
            // Arrange
            var items = new[] { "AAPL", "MSFT" };

            // Act
            var result = new PagedResult<string>(
                items,
                pageNumber: 1,
                pageSize: 2,
                totalCount: 5);

            // Assert
            Assert.Equal(items, result.Items);
            Assert.Equal(1, result.PageNumber);
            Assert.Equal(2, result.PageSize);
            Assert.Equal(5, result.TotalCount);
            Assert.Equal(3, result.TotalPages);
            Assert.False(result.HasPreviousPage);
            Assert.True(result.HasNextPage);
        }

        [Fact]
        public void Constructor_NullItems_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() =>
                new PagedResult<string>(
                    null!,
                    pageNumber: 1,
                    pageSize: 10,
                    totalCount: 0));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Constructor_InvalidPageNumber_ThrowsArgumentOutOfRangeException(
            int pageNumber)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new PagedResult<string>(
                    Array.Empty<string>(),
                    pageNumber,
                    pageSize: 10,
                    totalCount: 0));
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void Constructor_InvalidPageSize_ThrowsArgumentOutOfRangeException(
            int pageSize)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new PagedResult<string>(
                    Array.Empty<string>(),
                    pageNumber: 1,
                    pageSize,
                    totalCount: 0));
        }

        [Fact]
        public void Constructor_NegativeTotalCount_ThrowsArgumentOutOfRangeException()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new PagedResult<string>(
                    Array.Empty<string>(),
                    pageNumber: 1,
                    pageSize: 10,
                    totalCount: -1));
        }

        [Fact]
        public void Constructor_ItemsCountExceedsPageSize_ThrowsArgumentException()
        {
            var items = new[] { "AAPL", "MSFT", "TSLA" };

            Assert.Throws<ArgumentException>(() =>
                new PagedResult<string>(
                    items,
                    pageNumber: 1,
                    pageSize: 2,
                    totalCount: 10));
        }

        [Fact]
        public void Constructor_ItemsCountExceedsTotalCount_ThrowsArgumentException()
        {
            var items = new[] { "AAPL", "MSFT" };

            Assert.Throws<ArgumentException>(() =>
                new PagedResult<string>(
                    items,
                    pageNumber: 1,
                    pageSize: 10,
                    totalCount: 1));
        }

        [Theory]
        [InlineData(0, 10, 0)]
        [InlineData(1, 10, 1)]
        [InlineData(10, 10, 1)]
        [InlineData(11, 10, 2)]
        [InlineData(20, 10, 2)]
        [InlineData(21, 10, 3)]
        [InlineData(100, 20, 5)]
        [InlineData(101, 20, 6)]
        public void TotalPages_ReturnsExpectedPageCount(
            int totalCount,
            int pageSize,
            int expectedTotalPages)
        {
            var result = new PagedResult<string>(
                Array.Empty<string>(),
                pageNumber: 1,
                pageSize,
                totalCount);

            Assert.Equal(expectedTotalPages, result.TotalPages);
        }

        [Theory]
        [InlineData(1, 30, false, true)]
        [InlineData(2, 30, true, true)]
        [InlineData(3, 30, true, false)]
        [InlineData(4, 30, true, false)]
        [InlineData(1, 10, false, false)]
        [InlineData(1, 0, false, false)]
        [InlineData(2, 0, false, false)]
        public void NavigationProperties_ReturnExpectedValues(
            int pageNumber,
            int totalCount,
            bool expectedHasPreviousPage,
            bool expectedHasNextPage)
        {
            var result = new PagedResult<string>(
                Array.Empty<string>(),
                pageNumber,
                pageSize: 10,
                totalCount);

            Assert.Equal(
                expectedHasPreviousPage,
                result.HasPreviousPage);

            Assert.Equal(
                expectedHasNextPage,
                result.HasNextPage);
        }

        [Fact]
        public void Constructor_EmptyItems_ReturnsEmptyCollection()
        {
            var result = new PagedResult<string>(
                Array.Empty<string>(),
                pageNumber: 1,
                pageSize: 10,
                totalCount: 0);

            Assert.Empty(result.Items);
            Assert.Equal(0, result.TotalCount);
            Assert.Equal(0, result.TotalPages);
            Assert.False(result.HasPreviousPage);
            Assert.False(result.HasNextPage);
        }

        [Fact]
        public void Constructor_PartialLastPage_ReturnsExpectedResult()
        {
            var result = new PagedResult<string>(
                new[] { "AAPL" },
                pageNumber: 3,
                pageSize: 10,
                totalCount: 21);

            Assert.Single(result.Items);
            Assert.Equal(3, result.TotalPages);
            Assert.True(result.HasPreviousPage);
            Assert.False(result.HasNextPage);
        }

        [Fact]
        public void Constructor_SourceCollectionModified_PreservesItems()
        {
            // Arrange
            var items = new List<string>
            {
                "AAPL",
                "MSFT"
            };

            var result = new PagedResult<string>(
                items,
                pageNumber: 1,
                pageSize: 10,
                totalCount: 2);

            // Act
            items.Clear();

            // Assert
            Assert.Equal(2, result.Items.Count);
            Assert.Contains("AAPL", result.Items);
            Assert.Contains("MSFT", result.Items);
        }
    }
}
