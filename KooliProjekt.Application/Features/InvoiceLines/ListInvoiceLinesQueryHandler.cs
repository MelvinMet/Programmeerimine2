using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using KooliProjekt.Application.Data;
using KooliProjekt.Application.Dto;
using KooliProjekt.Application.Infrastructure.Paging;
using KooliProjekt.Application.Infrastructure.Results;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace KooliProjekt.Application.Features.InvoiceLines
{
    public class ListInvoiceLinesQueryHandler : IRequestHandler<ListInvoiceLinesQuery, OperationResult<PagedResult<InvoiceLineListItemDto>>>
    {
        private readonly ApplicationDbContext _dbContext;

        public ListInvoiceLinesQueryHandler(ApplicationDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<OperationResult<PagedResult<InvoiceLineListItemDto>>> Handle(ListInvoiceLinesQuery request, CancellationToken cancellationToken)
        {
            var result = new OperationResult<PagedResult<InvoiceLineListItemDto>>();
            result.Value = PagedResult<InvoiceLineListItemDto>.Empty(request.PageSize);
            if ((request.BookingId.HasValue && request.BookingId <= 0) ||
                (request.MinPrice.HasValue && request.MaxPrice.HasValue && request.MinPrice > request.MaxPrice) ||
                (request.MinTotal.HasValue && request.MaxTotal.HasValue && request.MinTotal > request.MaxTotal)) return result;

            var query = _dbContext.InvoiceLines.AsQueryable();
            if (request.BookingId.HasValue) query = query.Where(line => line.BookingId == request.BookingId.Value);
            if (!string.IsNullOrWhiteSpace(request.LineItem))
            {
                var lineItem = request.LineItem.Trim();
                query = query.Where(line => line.LineItem.Contains(lineItem));
            }
            if (!string.IsNullOrWhiteSpace(request.Unit))
            {
                var unit = request.Unit.Trim();
                query = query.Where(line => line.Unit == unit);
            }
            if (request.MinPrice.HasValue) query = query.Where(line => line.Price >= request.MinPrice.Value);
            if (request.MaxPrice.HasValue) query = query.Where(line => line.Price <= request.MaxPrice.Value);
            if (request.MinTotal.HasValue) query = query.Where(line => line.Total >= request.MinTotal.Value);
            if (request.MaxTotal.HasValue) query = query.Where(line => line.Total <= request.MaxTotal.Value);

            result.Value = await query
                .AsNoTracking()
                .OrderBy(item => item.Id)
                .Select(item => new InvoiceLineListItemDto
                {
                    Id = item.Id,
                    LineItem = item.LineItem,
                    Unit = item.Unit,
                    Price = item.Price,
                    Quantity = item.Quantity,
                    Total = item.Total,
                    BookingId = item.BookingId
                })
                .GetPagedAsync(request.Page, request.PageSize, cancellationToken);

            return result;
        }
    }
}
