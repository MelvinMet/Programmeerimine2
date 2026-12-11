using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using KooliProjekt.Application.Data;
using KooliProjekt.Application.Data.Repositories;
using KooliProjekt.Application.Dto;
using KooliProjekt.Application.Infrastructure.Paging;
using KooliProjekt.Application.Infrastructure.Results;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace KooliProjekt.Application.Features.Cars
{
    public class ListCarsQueryHandler : IRequestHandler<ListCarsQuery, OperationResult<PagedResult<CarListItemDto>>>
    {
        private readonly IBaseRepository<Car> _repository;

        public ListCarsQueryHandler(IBaseRepository<Car> repository)
        {
            _repository = repository;
        }

        public async Task<OperationResult<PagedResult<CarListItemDto>>> Handle(ListCarsQuery request, CancellationToken cancellationToken)
        {
            var result = new OperationResult<PagedResult<CarListItemDto>>();
            result.Value = await _repository.Query()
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
