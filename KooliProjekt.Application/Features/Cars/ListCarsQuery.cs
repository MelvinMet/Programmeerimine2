using KooliProjekt.Application.Dto;
using KooliProjekt.Application.Infrastructure.Paging;
using KooliProjekt.Application.Infrastructure.Results;
using MediatR;

namespace KooliProjekt.Application.Features.Cars
{
    public class ListCarsQuery : IRequest<OperationResult<PagedResult<CarListItemDto>>>
    {
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 10;
        public string RegistrationNo { get; set; }
        public string ModelName { get; set; }
        public string ManufacturerName { get; set; }
        public decimal? MinKmRate { get; set; }
        public decimal? MaxKmRate { get; set; }
        public decimal? MinHourlyRate { get; set; }
        public decimal? MaxHourlyRate { get; set; }
        public bool? IsAvailable { get; set; }
    }
}
