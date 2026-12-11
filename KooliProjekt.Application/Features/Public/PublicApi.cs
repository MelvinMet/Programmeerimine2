using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using KooliProjekt.Application.Data;
using KooliProjekt.Application.Data.Repositories;
using KooliProjekt.Application.Dto;
using KooliProjekt.Application.Infrastructure;
using KooliProjekt.Application.Infrastructure.Results;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace KooliProjekt.Application.Features.Public
{
    public class MyProfileQuery : IRequest<OperationResult<UserDto>> { }
    public class UpdateMyProfileCommand : IRequest<OperationResult>
    {
        public string Name { get; set; }
        public string Phone { get; set; }
        public string Email { get; set; }
    }
    public class AvailableCarsQuery : IRequest<OperationResult<CarListItemDto[]>> { }
    public class MyBookingsQuery : IRequest<OperationResult<BookingDto[]>> { }
    public class MyInvoicesQuery : IRequest<OperationResult<MyInvoiceDto[]>> { }
    public class RentCarCommand : IRequest<OperationResult<int>>
    {
        public int CarId { get; set; }
        public decimal StartKm { get; set; }
    }
    public class FinishMyRentalCommand : IRequest<OperationResult> { public decimal FinishKm { get; set; } }

    public class MyInvoiceDto
    {
        public int Id { get; set; }
        public DateTime InvoiceDate { get; set; }
        public DateTime DueDate { get; set; }
        public bool IsPaid { get; set; }
    }

    public class MyProfileQueryHandler : IRequestHandler<MyProfileQuery, OperationResult<UserDto>>
    {
        private readonly IUserRepository _users;
        private readonly IUserProvider _user;
        public MyProfileQueryHandler(IUserRepository users, IUserProvider user) { _users = users; _user = user; }
        public async Task<OperationResult<UserDto>> Handle(MyProfileQuery request, CancellationToken token)
        {
            var id = _user.UserId();
            var value = id == null ? null : await _users.Query().AsNoTracking().Where(u => u.Id == id)
                .Select(u => new UserDto { Id = u.Id, Name = u.Name, Email = u.Email, Phone = u.Phone }).FirstOrDefaultAsync(token);
            return new OperationResult<UserDto>(value);
        }
    }

    public class UpdateMyProfileCommandHandler : IRequestHandler<UpdateMyProfileCommand, OperationResult>
    {
        private readonly IUserRepository _users; private readonly IUserProvider _user; private readonly IUnitOfWork _unitOfWork;
        public UpdateMyProfileCommandHandler(IUserRepository users, IUserProvider user, IUnitOfWork unitOfWork) { _users = users; _user = user; _unitOfWork = unitOfWork; }
        public async Task<OperationResult> Handle(UpdateMyProfileCommand request, CancellationToken token)
        {
            var result = new OperationResult(); var id = _user.UserId();
            var user = id == null ? null : await _users.Query().FirstOrDefaultAsync(u => u.Id == id, token);
            if (user == null) return result.AddError("Sisselogitud kasutajat ei leitud.");
            if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Length > 25 || request.Name.Length < 2) result.AddPropertyError("Name", "Nimi peab olema 2–25 märki.");
            if (string.IsNullOrWhiteSpace(request.Phone) || request.Phone.Length > 20 || request.Phone.Length < 5) result.AddPropertyError("Phone", "Telefon peab olema 5–20 märki.");
            if (string.IsNullOrWhiteSpace(request.Email) || !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(request.Email)) result.AddPropertyError("Email", "Sisesta korrektne e-posti aadress.");
            if (result.HasErrors) return result;
            if (await _users.Query().AnyAsync(u => u.Id != id && u.Email == request.Email, token)) return result.AddPropertyError("Email", "See e-posti aadress on juba kasutusel.");
            user.Name = request.Name; user.Phone = request.Phone; user.Email = request.Email;
            await _unitOfWork.SaveChangesAsync(token); return result;
        }
    }

    public class AvailableCarsQueryHandler : IRequestHandler<AvailableCarsQuery, OperationResult<CarListItemDto[]>>
    {
        private readonly ICarRepository _cars;
        public AvailableCarsQueryHandler(ICarRepository cars) { _cars = cars; }
        public async Task<OperationResult<CarListItemDto[]>> Handle(AvailableCarsQuery request, CancellationToken token)
        {
            var now = DateTime.UtcNow;
            var cars = await _cars.Query().AsNoTracking().Where(c => !c.Bookings.Any(b => b.Started <= now && b.Finished > now))
                .OrderBy(c => c.Id).Select(c => new CarListItemDto { Id = c.Id, RegistrationNo = c.RegistrationNo, ModelName = c.CarModel.Name, ManufacturerName = c.CarModel.CarManufacturer.Name }).ToArrayAsync(token);
            return new OperationResult<CarListItemDto[]>(cars);
        }
    }

    public class MyBookingsQueryHandler : IRequestHandler<MyBookingsQuery, OperationResult<BookingDto[]>>
    {
        private readonly IBookingRepository _bookings; private readonly IUserProvider _user;
        public MyBookingsQueryHandler(IBookingRepository bookings, IUserProvider user) { _bookings = bookings; _user = user; }
        public async Task<OperationResult<BookingDto[]>> Handle(MyBookingsQuery request, CancellationToken token)
        {
            var id = _user.UserId();
            var rows = id == null ? Array.Empty<BookingDto>() : await _bookings.Query().AsNoTracking().Where(b => b.UserId == id)
                .OrderByDescending(b => b.Started).Select(b => new BookingDto { Id = b.Id, Started = b.Started, Finished = b.Finished, RegistrationNo = b.Car.RegistrationNo, CarId = b.CarId, UserId = b.UserId, StartKm = b.StartKm, FinishKm = b.FinishKm, KmRate = b.KmRate, HourlyRate = b.HourlyRate }).ToArrayAsync(token);
            return new OperationResult<BookingDto[]>(rows);
        }
    }

    public class MyInvoicesQueryHandler : IRequestHandler<MyInvoicesQuery, OperationResult<MyInvoiceDto[]>>
    {
        private readonly IInvoiceRepository _invoices; private readonly IUserProvider _user;
        public MyInvoicesQueryHandler(IInvoiceRepository invoices, IUserProvider user) { _invoices = invoices; _user = user; }
        public async Task<OperationResult<MyInvoiceDto[]>> Handle(MyInvoicesQuery request, CancellationToken token)
        {
            var id = _user.UserId();
            var rows = id == null ? Array.Empty<MyInvoiceDto>() : await _invoices.Query().AsNoTracking().Where(i => i.UserId == id).OrderByDescending(i => i.InvoiceDate)
                .Select(i => new MyInvoiceDto { Id = i.Id, InvoiceDate = i.InvoiceDate, DueDate = i.DueDate, IsPaid = i.IsPaid }).ToArrayAsync(token);
            return new OperationResult<MyInvoiceDto[]>(rows);
        }
    }

    public class RentCarCommandHandler : IRequestHandler<RentCarCommand, OperationResult<int>>
    {
        private readonly IUnitOfWork _unitOfWork; private readonly IUserProvider _user;
        public RentCarCommandHandler(IUnitOfWork unitOfWork, IUserProvider user) { _unitOfWork = unitOfWork; _user = user; }
        public async Task<OperationResult<int>> Handle(RentCarCommand request, CancellationToken token)
        {
            var result = new OperationResult<int>(); var id = _user.UserId(); var now = DateTime.UtcNow;
            if (id == null || !await _unitOfWork.Users.Query().AnyAsync(u => u.Id == id, token)) return result.AddError("Sisselogitud kasutajat ei leitud.");
            if (request.StartKm < 0) return result.AddPropertyError("StartKm", "Läbisõit ei saa olla negatiivne.");
            if (await _unitOfWork.Bookings.Query().AnyAsync(b => b.UserId == id && b.Started <= now && b.Finished > now, token)) return result.AddError("Sul on juba aktiivne autorent.");
            var car = await _unitOfWork.Cars.Query().FirstOrDefaultAsync(c => c.Id == request.CarId, token);
            if (car == null) return result.AddError("Autot ei leitud.");
            if (await _unitOfWork.Bookings.Query().AnyAsync(b => b.CarId == request.CarId && b.Started <= now && b.Finished > now, token)) return result.AddError("See auto pole praegu saadaval.");
            var booking = new Booking { UserId = id.Value, CarId = car.Id, Started = now, Finished = DateTime.MaxValue, StartKm = request.StartKm, FinishKm = request.StartKm, KmRate = car.CarModel.KmRate, HourlyRate = car.CarModel.HourlyRate };
            await _unitOfWork.Bookings.AddAsync(booking, token); await _unitOfWork.SaveChangesAsync(token); result.Value = booking.Id; return result;
        }
    }

    public class FinishMyRentalCommandHandler : IRequestHandler<FinishMyRentalCommand, OperationResult>
    {
        private readonly IUnitOfWork _unitOfWork; private readonly IUserProvider _user;
        public FinishMyRentalCommandHandler(IUnitOfWork unitOfWork, IUserProvider user) { _unitOfWork = unitOfWork; _user = user; }
        public async Task<OperationResult> Handle(FinishMyRentalCommand request, CancellationToken token)
        {
            var result = new OperationResult(); var id = _user.UserId(); var now = DateTime.UtcNow;
            var booking = id == null ? null : await _unitOfWork.Bookings.Query().Where(b => b.UserId == id && b.Started <= now && b.Finished > now).FirstOrDefaultAsync(token);
            if (booking == null) return result.AddError("Sul pole aktiivset autorenti.");
            if (request.FinishKm < booking.StartKm) return result.AddPropertyError("FinishKm", "Lõpp-läbisõit ei saa olla alg-läbisõidust väiksem.");
            booking.FinishKm = request.FinishKm; booking.Finished = now;
            await _unitOfWork.SaveChangesAsync(token); return result;
        }
    }
}
