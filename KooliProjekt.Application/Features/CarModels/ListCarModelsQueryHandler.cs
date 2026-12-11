using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using KooliProjekt.Application.Data;
using KooliProjekt.Application.Dto;
using KooliProjekt.Application.Infrastructure.Paging;
using KooliProjekt.Application.Infrastructure.Results;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace KooliProjekt.Application.Features.CarModels
{
    public class ListCarModelsQueryHandler : IRequestHandler<ListCarModelsQuery, OperationResult<PagedResult<CarModelListItemDto>>>
    {
        private readonly ApplicationDbContext _dbContext;

        public ListCarModelsQueryHandler(ApplicationDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<OperationResult<PagedResult<CarModelListItemDto>>> Handle(ListCarModelsQuery request, CancellationToken cancellationToken)
        {
            var result = new OperationResult<PagedResult<CarModelListItemDto>>();
            result.Value = PagedResult<CarModelListItemDto>.Empty(request.PageSize);
            if ((request.CarManufacturerId.HasValue && request.CarManufacturerId <= 0) ||
                (request.MinKmRate.HasValue && request.MaxKmRate.HasValue && request.MinKmRate > request.MaxKmRate) ||
                (request.MinHourlyRate.HasValue && request.MaxHourlyRate.HasValue && request.MinHourlyRate > request.MaxHourlyRate)) return result;

            var query = _dbContext.CarModels.AsQueryable();
            if (!string.IsNullOrWhiteSpace(request.Name))
            {
                var name = request.Name.Trim();
                query = query.Where(model => model.Name.Contains(name));
            }
            if (request.CarManufacturerId.HasValue) query = query.Where(model => model.CarManufacturerId == request.CarManufacturerId.Value);
            if (request.MinKmRate.HasValue) query = query.Where(model => model.KmRate >= request.MinKmRate.Value);
            if (request.MaxKmRate.HasValue) query = query.Where(model => model.KmRate <= request.MaxKmRate.Value);
            if (request.MinHourlyRate.HasValue) query = query.Where(model => model.HourlyRate >= request.MinHourlyRate.Value);
            if (request.MaxHourlyRate.HasValue) query = query.Where(model => model.HourlyRate <= request.MaxHourlyRate.Value);

            result.Value = await query
                .AsNoTracking()
                .OrderBy(item => item.Id)
                .Select(item => new CarModelListItemDto
                {
                    Id = item.Id,
                    Name = item.Name,
                    ManufacturerName = item.CarManufacturer.Name
                })
                .GetPagedAsync(request.Page, request.PageSize, cancellationToken);

            return result;
        }
    }
}
