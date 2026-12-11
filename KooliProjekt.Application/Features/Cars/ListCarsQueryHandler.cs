using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using KooliProjekt.Application.Data;
using KooliProjekt.Application.Dto;
using KooliProjekt.Application.Infrastructure.Paging;
using KooliProjekt.Application.Infrastructure.Results;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace KooliProjekt.Application.Features.Cars
{
    public class ListCarsQueryHandler : IRequestHandler<ListCarsQuery, OperationResult<PagedResult<CarListItemDto>>>
    {
        private readonly ApplicationDbContext _dbContext;

        public ListCarsQueryHandler(ApplicationDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<OperationResult<PagedResult<CarListItemDto>>> Handle(ListCarsQuery request, CancellationToken cancellationToken)
        {
            var result = new OperationResult<PagedResult<CarListItemDto>>();
            result.Value = PagedResult<CarListItemDto>.Empty(request.PageSize);
            if ((request.MinKmRate.HasValue && request.MaxKmRate.HasValue && request.MinKmRate > request.MaxKmRate) ||
                (request.MinHourlyRate.HasValue && request.MaxHourlyRate.HasValue && request.MinHourlyRate > request.MaxHourlyRate)) return result;

            var query = _dbContext.Cars.AsQueryable();
            if (!string.IsNullOrWhiteSpace(request.RegistrationNo))
            {
                var registrationNo = request.RegistrationNo.Trim();
                query = query.Where(car => car.RegistrationNo.Contains(registrationNo));
            }
            if (!string.IsNullOrWhiteSpace(request.ModelName))
            {
                var modelName = request.ModelName.Trim();
                query = query.Where(car => car.CarModel.Name.Contains(modelName));
            }
            if (!string.IsNullOrWhiteSpace(request.ManufacturerName))
            {
                var manufacturerName = request.ManufacturerName.Trim();
                query = query.Where(car => car.CarModel.CarManufacturer.Name.Contains(manufacturerName));
            }
            if (request.MinKmRate.HasValue) query = query.Where(car => car.CarModel.KmRate >= request.MinKmRate.Value);
            if (request.MaxKmRate.HasValue) query = query.Where(car => car.CarModel.KmRate <= request.MaxKmRate.Value);
            if (request.MinHourlyRate.HasValue) query = query.Where(car => car.CarModel.HourlyRate >= request.MinHourlyRate.Value);
            if (request.MaxHourlyRate.HasValue) query = query.Where(car => car.CarModel.HourlyRate <= request.MaxHourlyRate.Value);
            if (request.IsAvailable.HasValue)
            {
                var now = System.DateTime.UtcNow;
                query = request.IsAvailable.Value
                    ? query.Where(car => !car.Bookings.Any(booking => booking.Started <= now && booking.Finished > now))
                    : query.Where(car => car.Bookings.Any(booking => booking.Started <= now && booking.Finished > now));
            }

            result.Value = await query
                .AsNoTracking()
                .OrderBy(item => item.Id)
                .Select(item => new CarListItemDto
                {
                    Id = item.Id,
                    RegistrationNo = item.RegistrationNo,
                    ModelName = item.CarModel.Name,
                    ManufacturerName = item.CarModel.CarManufacturer.Name
                })
                .GetPagedAsync(request.Page, request.PageSize, cancellationToken);

            return result;
        }
    }
}
