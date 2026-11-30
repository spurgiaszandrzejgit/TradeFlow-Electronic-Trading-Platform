
namespace TradeFlow.Application.Common.Models
{
    /// <summary>
    /// Represents a page of results with pagination metadata.
    /// </summary>
    public sealed class PagedResult<T>
    {
        public IReadOnlyCollection<T> Items { get; }

        public int PageNumber { get; }

        public int PageSize { get; }

        public int TotalCount { get; }

        public int TotalPages =>
            (int)Math.Ceiling((decimal)TotalCount / PageSize);

        public bool HasPreviousPage =>
            TotalPages > 0 && PageNumber > 1;

        public bool HasNextPage =>
            PageNumber < TotalPages;

        public PagedResult(
            IEnumerable<T> items,
            int pageNumber,
            int pageSize,
            int totalCount)
        {
            ArgumentNullException.ThrowIfNull(items);

            if (pageNumber <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(pageNumber));
            }

            if (pageSize <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(pageSize));
            }

            if (totalCount < 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(totalCount));
            }

            var materializedItems = items.ToList();

            if (materializedItems.Count > pageSize ||
                materializedItems.Count > totalCount)
            {
                throw new ArgumentException(
                    "The number of items exceeds pagination limits.",
                    nameof(items));
            }

            Items = materializedItems.AsReadOnly();
            PageNumber = pageNumber;
            PageSize = pageSize;
            TotalCount = totalCount;
        }
    }
}
