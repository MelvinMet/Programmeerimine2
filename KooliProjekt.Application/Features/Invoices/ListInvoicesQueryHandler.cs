using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using KooliProjekt.Application.Data;
using KooliProjekt.Application.Dto;
using KooliProjekt.Application.Infrastructure.Paging;
using KooliProjekt.Application.Infrastructure.Results;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace KooliProjekt.Application.Features.Invoices
{
    public class ListInvoicesQueryHandler : IRequestHandler<ListInvoicesQuery, OperationResult<PagedResult<InvoiceListItemDto>>>
    {
        private readonly ApplicationDbContext _dbContext;

        public ListInvoicesQueryHandler(ApplicationDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<OperationResult<PagedResult<InvoiceListItemDto>>> Handle(ListInvoicesQuery request, CancellationToken cancellationToken)
        {
            var result = new OperationResult<PagedResult<InvoiceListItemDto>>();
            result.Value = PagedResult<InvoiceListItemDto>.Empty(request.PageSize);
            if ((request.UserId.HasValue && request.UserId <= 0) ||
                (request.InvoiceDateFrom.HasValue && request.InvoiceDateTo.HasValue && request.InvoiceDateFrom > request.InvoiceDateTo) ||
                (request.DueDateFrom.HasValue && request.DueDateTo.HasValue && request.DueDateFrom > request.DueDateTo)) return result;

            var query = _dbContext.Invoices.AsQueryable();
            if (request.UserId.HasValue) query = query.Where(invoice => invoice.UserId == request.UserId.Value);
            if (request.InvoiceDateFrom.HasValue) query = query.Where(invoice => invoice.InvoiceDate >= request.InvoiceDateFrom.Value);
            if (request.InvoiceDateTo.HasValue) query = query.Where(invoice => invoice.InvoiceDate <= request.InvoiceDateTo.Value);
            if (request.DueDateFrom.HasValue) query = query.Where(invoice => invoice.DueDate >= request.DueDateFrom.Value);
            if (request.DueDateTo.HasValue) query = query.Where(invoice => invoice.DueDate <= request.DueDateTo.Value);
            if (request.IsPaid.HasValue) query = query.Where(invoice => invoice.IsPaid == request.IsPaid.Value);

            result.Value = await query
                .AsNoTracking()
                .OrderBy(item => item.Id)
                .Select(item => new InvoiceListItemDto
                {
                    Id = item.Id,
                    InvoiceDate = item.InvoiceDate,
                    DueDate = item.DueDate,
                    UserName = item.User.Name,
                    IsPaid = item.IsPaid,
                    Total = item.InvoiceLines.Sum(line => line.Total)
                })
                .GetPagedAsync(request.Page, request.PageSize, cancellationToken);

            return result;
        }
    }
}
