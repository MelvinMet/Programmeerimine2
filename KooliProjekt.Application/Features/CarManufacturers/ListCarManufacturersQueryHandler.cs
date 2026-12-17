using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using KooliProjekt.Application.Data;
using KooliProjekt.Application.Dto;
using KooliProjekt.Application.Infrastructure.Paging;
using KooliProjekt.Application.Infrastructure.Results;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace KooliProjekt.Application.Features.CarManufacturers
{
    public class ListCarManufacturersQueryHandler : IRequestHandler<ListCarManufacturersQuery, OperationResult<PagedResult<CarManufacturerListItemDto>>>
    {
        private readonly ApplicationDbContext _dbContext;

        public ListCarManufacturersQueryHandler(ApplicationDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<OperationResult<PagedResult<CarManufacturerListItemDto>>> Handle(ListCarManufacturersQuery request, CancellationToken cancellationToken)
        {
            var result = new OperationResult<PagedResult<CarManufacturerListItemDto>>();
            if (request.Id <= 0)
            {
                result.Value = PagedResult<CarManufacturerListItemDto>.Empty(request.PageSize);
                return result;
            }

            var query = _dbContext.CarManufacturers.AsQueryable();
            if (request.Id.HasValue) query = query.Where(item => item.Id == request.Id.Value);
            if (request.HasModels.HasValue) query = query.Where(item => item.CarModels.Any() == request.HasModels.Value);
            if (!string.IsNullOrWhiteSpace(request.Name))
            {
                var name = request.Name.Trim();
                query = query.Where(manufacturer => manufacturer.Name.Contains(name));
            }

            result.Value = await query
                .AsNoTracking()
                .OrderBy(item => item.Id)
                .Select(item => new CarManufacturerListItemDto
                {
                    Id = item.Id,
                    Name = item.Name
                })
                .GetPagedAsync(request.Page, request.PageSize, cancellationToken);

            return result;
        }
    }
}
