using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using KooliProjekt.Application.Data;
using KooliProjekt.Application.Data.Repositories;
using KooliProjekt.Application.Dto;
using KooliProjekt.Application.Infrastructure.Results;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace KooliProjekt.Application.Features.CarModels
{
    public class GetCarModelQueryHandler : IRequestHandler<GetCarModelQuery, OperationResult<CarModelDto>>
    {
        private readonly IBaseRepository<CarModel> _repository;

        public GetCarModelQueryHandler(IBaseRepository<CarModel> repository)
        {
            _repository = repository;
        }

        public async Task<OperationResult<CarModelDto>> Handle(GetCarModelQuery request, CancellationToken cancellationToken)
        {
            var result = new OperationResult<CarModelDto>();
            result.Value = await _repository.Query()
                .AsNoTracking()
                .Where(item => item.Id == request.Id)
                .Select(item => new CarModelDto
                {
                    Id = item.Id,
                    Name = item.Name,
                    ManufacturerName = item.CarManufacturer.Name,
                    CarManufacturerId = item.CarManufacturerId,
                    KmRate = item.KmRate,
                    HourlyRate = item.HourlyRate,
                    CarCount = item.Cars.Count
                })
                .FirstOrDefaultAsync(cancellationToken);

            return result;
        }
    }
}
