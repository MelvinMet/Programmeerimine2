using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using KooliProjekt.Application.Data;
using KooliProjekt.Application.Dto;
using KooliProjekt.Application.Infrastructure.Paging;
using KooliProjekt.Application.Infrastructure.Results;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace KooliProjekt.Application.Features.Bookings
{
    public class ListBookingsQueryHandler : IRequestHandler<ListBookingsQuery, OperationResult<PagedResult<BookingListItemDto>>>
    {
        private readonly ApplicationDbContext _dbContext;

        public ListBookingsQueryHandler(ApplicationDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<OperationResult<PagedResult<BookingListItemDto>>> Handle(ListBookingsQuery request, CancellationToken cancellationToken)
        {
            var result = new OperationResult<PagedResult<BookingListItemDto>>();
            result.Value = PagedResult<BookingListItemDto>.Empty(request.PageSize);
            var startedTo = DateFilter.InclusiveEnd(request.StartedTo);
            if ((request.UserId.HasValue && request.UserId <= 0) || (request.CarId.HasValue && request.CarId <= 0) ||
                (request.StartedFrom.HasValue && startedTo.HasValue && request.StartedFrom > startedTo) ||
                (request.MinStartKm.HasValue && request.MaxStartKm.HasValue && request.MinStartKm > request.MaxStartKm)) return result;

            var query = _dbContext.Bookings.AsQueryable();
            if (request.UserId.HasValue) query = query.Where(booking => booking.UserId == request.UserId.Value);
            if (request.CarId.HasValue) query = query.Where(booking => booking.CarId == request.CarId.Value);
            if (request.StartedFrom.HasValue) query = query.Where(booking => booking.Started >= request.StartedFrom.Value);
            if (startedTo.HasValue) query = query.Where(booking => booking.Started <= startedTo.Value);
            if (request.MinStartKm.HasValue) query = query.Where(booking => booking.StartKm >= request.MinStartKm.Value);
            if (request.MaxStartKm.HasValue) query = query.Where(booking => booking.StartKm <= request.MaxStartKm.Value);
            if (request.IsActive.HasValue)
            {
                var now = System.DateTime.UtcNow;
                query = request.IsActive.Value
                    ? query.Where(booking => booking.Started <= now && booking.Finished > now)
                    : query.Where(booking => booking.Finished <= now || booking.Started > now);
            }

            result.Value = await query
                .AsNoTracking()
                .OrderBy(item => item.Id)
                .Select(item => new BookingListItemDto
                {
                    Id = item.Id,
                    Started = item.Started,
                    Finished = item.Finished,
                    RegistrationNo = item.Car.RegistrationNo,
                    UserName = item.User.Name
                })
                .GetPagedAsync(request.Page, request.PageSize, cancellationToken);

            return result;
        }
    }
}
