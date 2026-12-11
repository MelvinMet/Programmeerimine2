using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using KooliProjekt.Application.Data;
using KooliProjekt.Application.Data.Repositories;
using KooliProjekt.Application.Dto;
using KooliProjekt.Application.Infrastructure.Results;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace KooliProjekt.Application.Features.Bookings
{
    public class GetBookingQueryHandler : IRequestHandler<GetBookingQuery, OperationResult<BookingDto>>
    {
        private readonly IBaseRepository<Booking> _repository;

        public GetBookingQueryHandler(IBaseRepository<Booking> repository)
        {
            _repository = repository;
        }

        public async Task<OperationResult<BookingDto>> Handle(GetBookingQuery request, CancellationToken cancellationToken)
        {
            var result = new OperationResult<BookingDto>();
            result.Value = await _repository.Query()
                .AsNoTracking()
                .Where(item => item.Id == request.Id)
                .Select(item => new BookingDto
                {
                    Id = item.Id,
                    Started = item.Started,
                    Finished = item.Finished,
                    RegistrationNo = item.Car.RegistrationNo,
                    UserName = item.User.Name,
                    CarId = item.CarId,
                    UserId = item.UserId,
                    StartKm = item.StartKm,
                    FinishKm = item.FinishKm,
                    KmRate = item.KmRate,
                    HourlyRate = item.HourlyRate
                })
                .FirstOrDefaultAsync(cancellationToken);

            return result;
        }
    }
}
