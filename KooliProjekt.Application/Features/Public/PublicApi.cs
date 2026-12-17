using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using KooliProjekt.Application.Data;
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
    public class AvailableCarsQuery : IRequest<OperationResult<CarListItemDto[]>>
    {
        public string RegistrationNo { get; set; }
        public string ModelName { get; set; }
        public string ManufacturerName { get; set; }
        public decimal? MinKmRate { get; set; }
        public decimal? MaxKmRate { get; set; }
        public decimal? MinHourlyRate { get; set; }
        public decimal? MaxHourlyRate { get; set; }
    }
    public class MyBookingsQuery : IRequest<OperationResult<BookingDto[]>>
    {
        public int? CarId { get; set; }
        public DateTime? StartedFrom { get; set; }
        public DateTime? StartedTo { get; set; }
        public bool? IsActive { get; set; }
    }
    public class MyInvoicesQuery : IRequest<OperationResult<MyInvoiceDto[]>>
    {
        public DateTime? InvoiceDateFrom { get; set; }
        public DateTime? InvoiceDateTo { get; set; }
        public bool? IsPaid { get; set; }
    }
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
        private readonly ApplicationDbContext _db;
        private readonly IUserProvider _user;
        public MyProfileQueryHandler(ApplicationDbContext db, IUserProvider user) { _db = db; _user = user; }
        public async Task<OperationResult<UserDto>> Handle(MyProfileQuery request, CancellationToken token)
        {
            var id = _user.UserId();
            var value = id == null ? null : await _db.Users.AsNoTracking().Where(u => u.Id == id)
                .Select(u => new UserDto { Id = u.Id, Name = u.Name, Email = u.Email, Phone = u.Phone }).FirstOrDefaultAsync(token);
            return new OperationResult<UserDto>(value);
        }
    }

    public class UpdateMyProfileCommandHandler : IRequestHandler<UpdateMyProfileCommand, OperationResult>
    {
        private readonly ApplicationDbContext _db; private readonly IUserProvider _user;
        public UpdateMyProfileCommandHandler(ApplicationDbContext db, IUserProvider user) { _db = db; _user = user; }
        public async Task<OperationResult> Handle(UpdateMyProfileCommand request, CancellationToken token)
        {
            var result = new OperationResult(); var id = _user.UserId();
            var user = id == null ? null : await _db.Users.FirstOrDefaultAsync(u => u.Id == id, token);
            if (user == null) return result.AddError("Sisselogitud kasutajat ei leitud.");
            if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Length > 25 || request.Name.Length < 2) result.AddPropertyError("Name", "Nimi peab olema 2–25 märki.");
            if (string.IsNullOrWhiteSpace(request.Phone) || request.Phone.Length > 20 || request.Phone.Length < 5) result.AddPropertyError("Phone", "Telefon peab olema 5–20 märki.");
            if (string.IsNullOrWhiteSpace(request.Email) || !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(request.Email)) result.AddPropertyError("Email", "Sisesta korrektne e-posti aadress.");
            if (result.HasErrors) return result;
            if (await _db.Users.AnyAsync(u => u.Id != id && u.Email == request.Email, token)) return result.AddPropertyError("Email", "See e-posti aadress on juba kasutusel.");
            user.Name = request.Name; user.Phone = request.Phone; user.Email = request.Email;
            await _db.SaveChangesAsync(token); return result;
        }
    }

    public class AvailableCarsQueryHandler : IRequestHandler<AvailableCarsQuery, OperationResult<CarListItemDto[]>>
    {
        private readonly ApplicationDbContext _db;
        public AvailableCarsQueryHandler(ApplicationDbContext db) { _db = db; }
        public async Task<OperationResult<CarListItemDto[]>> Handle(AvailableCarsQuery request, CancellationToken token)
        {
            if ((request.MinKmRate.HasValue && request.MaxKmRate.HasValue && request.MinKmRate > request.MaxKmRate) ||
                (request.MinHourlyRate.HasValue && request.MaxHourlyRate.HasValue && request.MinHourlyRate > request.MaxHourlyRate))
                return new OperationResult<CarListItemDto[]>(Array.Empty<CarListItemDto>());
            var now = DateTime.UtcNow;
            var query = _db.Cars.AsNoTracking().Where(c => !c.Bookings.Any(b => b.Started <= now && b.Finished > now));
            if (!string.IsNullOrWhiteSpace(request.RegistrationNo)) query = query.Where(c => c.RegistrationNo.Contains(request.RegistrationNo.Trim()));
            if (!string.IsNullOrWhiteSpace(request.ModelName)) query = query.Where(c => c.CarModel.Name.Contains(request.ModelName.Trim()));
            if (!string.IsNullOrWhiteSpace(request.ManufacturerName)) query = query.Where(c => c.CarModel.CarManufacturer.Name.Contains(request.ManufacturerName.Trim()));
            if (request.MinKmRate.HasValue) query = query.Where(c => c.CarModel.KmRate >= request.MinKmRate.Value);
            if (request.MaxKmRate.HasValue) query = query.Where(c => c.CarModel.KmRate <= request.MaxKmRate.Value);
            if (request.MinHourlyRate.HasValue) query = query.Where(c => c.CarModel.HourlyRate >= request.MinHourlyRate.Value);
            if (request.MaxHourlyRate.HasValue) query = query.Where(c => c.CarModel.HourlyRate <= request.MaxHourlyRate.Value);
            var cars = await query
                .OrderBy(c => c.Id).Select(c => new CarListItemDto { Id = c.Id, RegistrationNo = c.RegistrationNo, ModelName = c.CarModel.Name, ManufacturerName = c.CarModel.CarManufacturer.Name }).ToArrayAsync(token);
            return new OperationResult<CarListItemDto[]>(cars);
        }
    }

    public class MyBookingsQueryHandler : IRequestHandler<MyBookingsQuery, OperationResult<BookingDto[]>>
    {
        private readonly ApplicationDbContext _db; private readonly IUserProvider _user;
        public MyBookingsQueryHandler(ApplicationDbContext db, IUserProvider user) { _db = db; _user = user; }
        public async Task<OperationResult<BookingDto[]>> Handle(MyBookingsQuery request, CancellationToken token)
        {
            var id = _user.UserId();
            var startedTo = DateFilter.InclusiveEnd(request.StartedTo);
            if ((request.CarId.HasValue && request.CarId <= 0) ||
                (request.StartedFrom.HasValue && startedTo.HasValue && request.StartedFrom > startedTo))
                return new OperationResult<BookingDto[]>(Array.Empty<BookingDto>());
            var query = _db.Bookings.AsNoTracking().Where(b => b.UserId == id);
            if (request.CarId.HasValue) query = query.Where(b => b.CarId == request.CarId.Value);
            if (request.StartedFrom.HasValue) query = query.Where(b => b.Started >= request.StartedFrom.Value);
            if (startedTo.HasValue) query = query.Where(b => b.Started <= startedTo.Value);
            if (request.IsActive.HasValue)
            {
                var now = DateTime.UtcNow;
                query = request.IsActive.Value
                    ? query.Where(b => b.Started <= now && b.Finished > now)
                    : query.Where(b => b.Finished <= now || b.Started > now);
            }
            var rows = id == null ? Array.Empty<BookingDto>() : await query
                .OrderByDescending(b => b.Started).Select(b => new BookingDto { Id = b.Id, Started = b.Started, Finished = b.Finished, RegistrationNo = b.Car.RegistrationNo, CarId = b.CarId, UserId = b.UserId, StartKm = b.StartKm, FinishKm = b.FinishKm, KmRate = b.KmRate, HourlyRate = b.HourlyRate }).ToArrayAsync(token);
            return new OperationResult<BookingDto[]>(rows);
        }
    }

    public class MyInvoicesQueryHandler : IRequestHandler<MyInvoicesQuery, OperationResult<MyInvoiceDto[]>>
    {
        private readonly ApplicationDbContext _db; private readonly IUserProvider _user;
        public MyInvoicesQueryHandler(ApplicationDbContext db, IUserProvider user) { _db = db; _user = user; }
        public async Task<OperationResult<MyInvoiceDto[]>> Handle(MyInvoicesQuery request, CancellationToken token)
        {
            var id = _user.UserId();
            var invoiceDateTo = DateFilter.InclusiveEnd(request.InvoiceDateTo);
            if (request.InvoiceDateFrom.HasValue && invoiceDateTo.HasValue && request.InvoiceDateFrom > invoiceDateTo)
                return new OperationResult<MyInvoiceDto[]>(Array.Empty<MyInvoiceDto>());
            var query = _db.Invoices.AsNoTracking().Where(i => i.UserId == id);
            if (request.InvoiceDateFrom.HasValue) query = query.Where(i => i.InvoiceDate >= request.InvoiceDateFrom.Value);
            if (invoiceDateTo.HasValue) query = query.Where(i => i.InvoiceDate <= invoiceDateTo.Value);
            if (request.IsPaid.HasValue) query = query.Where(i => i.IsPaid == request.IsPaid.Value);
            var rows = id == null ? Array.Empty<MyInvoiceDto>() : await query.OrderByDescending(i => i.InvoiceDate)
                .Select(i => new MyInvoiceDto { Id = i.Id, InvoiceDate = i.InvoiceDate, DueDate = i.DueDate, IsPaid = i.IsPaid }).ToArrayAsync(token);
            return new OperationResult<MyInvoiceDto[]>(rows);
        }
    }

    public class RentCarCommandHandler : IRequestHandler<RentCarCommand, OperationResult<int>>
    {
        private readonly ApplicationDbContext _db; private readonly IUserProvider _user;
        public RentCarCommandHandler(ApplicationDbContext db, IUserProvider user) { _db = db; _user = user; }
        public async Task<OperationResult<int>> Handle(RentCarCommand request, CancellationToken token)
        {
            var result = new OperationResult<int>(); var id = _user.UserId(); var now = DateTime.UtcNow;
            if (id == null || !await _db.Users.AnyAsync(u => u.Id == id, token)) return result.AddError("Sisselogitud kasutajat ei leitud.");
            if (request.StartKm < 0) return result.AddPropertyError("StartKm", "Läbisõit ei saa olla negatiivne.");
            if (await _db.Bookings.AnyAsync(b => b.UserId == id && b.Started <= now && b.Finished > now, token)) return result.AddError("Sul on juba aktiivne autorent.");
            var car = await _db.Cars.Include(c => c.CarModel).FirstOrDefaultAsync(c => c.Id == request.CarId, token);
            if (car == null) return result.AddError("Autot ei leitud.");
            if (await _db.Bookings.AnyAsync(b => b.CarId == request.CarId && b.Started <= now && b.Finished > now, token)) return result.AddError("See auto pole praegu saadaval.");
            var booking = new Booking { UserId = id.Value, CarId = car.Id, Started = now, Finished = DateTime.MaxValue, StartKm = request.StartKm, FinishKm = request.StartKm, KmRate = car.CarModel.KmRate, HourlyRate = car.CarModel.HourlyRate };
            _db.Bookings.Add(booking); await _db.SaveChangesAsync(token); result.Value = booking.Id; return result;
        }
    }

    public class FinishMyRentalCommandHandler : IRequestHandler<FinishMyRentalCommand, OperationResult>
    {
        private readonly ApplicationDbContext _db; private readonly IUserProvider _user;
        public FinishMyRentalCommandHandler(ApplicationDbContext db, IUserProvider user) { _db = db; _user = user; }
        public async Task<OperationResult> Handle(FinishMyRentalCommand request, CancellationToken token)
        {
            var result = new OperationResult(); var id = _user.UserId(); var now = DateTime.UtcNow;
            var booking = id == null ? null : await _db.Bookings.Where(b => b.UserId == id && b.Started <= now && b.Finished > now).FirstOrDefaultAsync(token);
            if (booking == null) return result.AddError("Sul pole aktiivset autorenti.");
            if (request.FinishKm < booking.StartKm) return result.AddPropertyError("FinishKm", "Lõpp-läbisõit ei saa olla alg-läbisõidust väiksem.");
            booking.FinishKm = request.FinishKm; booking.Finished = now;
            await _db.SaveChangesAsync(token); return result;
        }
    }
}
