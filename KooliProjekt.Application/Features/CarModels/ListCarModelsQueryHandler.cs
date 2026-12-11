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

namespace KooliProjekt.Application.Features.CarModels
{
    public class ListCarModelsQueryHandler : IRequestHandler<ListCarModelsQuery, OperationResult<PagedResult<CarModelListItemDto>>>
    {
        private readonly IBaseRepository<CarModel> _repository;

        public ListCarModelsQueryHandler(IBaseRepository<CarModel> repository)
        {
            _repository = repository;
        }

        public async Task<OperationResult<PagedResult<CarModelListItemDto>>> Handle(ListCarModelsQuery request, CancellationToken cancellationToken)
        {
            var result = new OperationResult<PagedResult<CarModelListItemDto>>();
            result.Value = await _repository.Query()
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
