using KooliProjekt.Application.Dto;
using KooliProjekt.Application.Infrastructure.Paging;
using KooliProjekt.Application.Infrastructure.Results;
using MediatR;
using System;

namespace KooliProjekt.Application.Features.Bookings
{
    public class ListBookingsQuery : IRequest<OperationResult<PagedResult<BookingListItemDto>>>
    {
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 10;
        public int? UserId { get; set; }
        public int? CarId { get; set; }
        public DateTime? StartedFrom { get; set; }
        public DateTime? StartedTo { get; set; }
        public decimal? MinStartKm { get; set; }
        public decimal? MaxStartKm { get; set; }
        public bool? IsActive { get; set; }
    }
}
