using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using KooliProjekt.Application.Infrastructure.Paging;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace KooliProjekt.Application.Data.Repositories
{
    public interface IBaseRepository<T> where T : class
    {
        IQueryable<T> Query();
        Task<PagedResult<T>> ListAsync(int pageNumber, int pageSize, CancellationToken cancellationToken = default);
        Task<T> GetByIdAsync(int id, CancellationToken cancellationToken = default);
        Task AddAsync(T entity, CancellationToken cancellationToken = default);
        void Update(T entity);
        void SetValues(T entity, object values);
        Task DeleteAsync(int id, CancellationToken cancellationToken = default);
    }

    public class BaseRepository<T> : IBaseRepository<T> where T : class
    {
        protected ApplicationDbContext DbContext { get; }
        protected BaseRepository(ApplicationDbContext dbContext) => DbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        public virtual IQueryable<T> Query() => DbContext.Set<T>();
        public virtual Task<PagedResult<T>> ListAsync(int pageNumber, int pageSize, CancellationToken cancellationToken = default)
            => Query().GetPagedAsync(pageNumber, pageSize, cancellationToken);
        public virtual Task<T> GetByIdAsync(int id, CancellationToken cancellationToken = default)
            => DbContext.Set<T>().FindAsync(new object[] { id }, cancellationToken).AsTask();
        public virtual async Task AddAsync(T entity, CancellationToken cancellationToken = default)
            => await DbContext.Set<T>().AddAsync(entity, cancellationToken);
        public virtual void Update(T entity) => DbContext.Set<T>().Update(entity);
        public virtual void SetValues(T entity, object values) => DbContext.Entry(entity).CurrentValues.SetValues(values);
        public virtual async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
        {
            var entity = await GetByIdAsync(id, cancellationToken);
            if (entity != null) DbContext.Set<T>().Remove(entity);
        }
    }

    public interface IUserRepository : IBaseRepository<User> { }
    public class UserRepository : BaseRepository<User>, IUserRepository { public UserRepository(ApplicationDbContext db) : base(db) { } }

    public interface ICarRepository : IBaseRepository<Car> { }
    public class CarRepository : BaseRepository<Car>, ICarRepository
    {
        public CarRepository(ApplicationDbContext db) : base(db) { }
        public override IQueryable<Car> Query() => DbContext.Cars.Include(c => c.CarModel).ThenInclude(m => m.CarManufacturer);
    }

    public interface IBookingRepository : IBaseRepository<Booking> { }
    public class BookingRepository : BaseRepository<Booking>, IBookingRepository
    {
        public BookingRepository(ApplicationDbContext db) : base(db) { }
        public override IQueryable<Booking> Query() => DbContext.Bookings.Include(b => b.Car).ThenInclude(c => c.CarModel).Include(b => b.User);
    }

    public interface IInvoiceRepository : IBaseRepository<Invoice> { }
    public class InvoiceRepository : BaseRepository<Invoice>, IInvoiceRepository
    {
        public InvoiceRepository(ApplicationDbContext db) : base(db) { }
        public override IQueryable<Invoice> Query() => DbContext.Invoices.Include(i => i.User).Include(i => i.InvoiceLines);
    }

    public interface IInvoiceLineRepository : IBaseRepository<InvoiceLine> { }
    public class InvoiceLineRepository : BaseRepository<InvoiceLine>, IInvoiceLineRepository
    {
        public InvoiceLineRepository(ApplicationDbContext db) : base(db) { }
        public override IQueryable<InvoiceLine> Query() => DbContext.InvoiceLines.Include(line => line.Booking);
    }

    public interface ICarModelRepository : IBaseRepository<CarModel> { }
    public class CarModelRepository : BaseRepository<CarModel>, ICarModelRepository
    {
        public CarModelRepository(ApplicationDbContext db) : base(db) { }
        public override IQueryable<CarModel> Query() => DbContext.CarModels.Include(m => m.CarManufacturer);
    }

    public interface ICarManufacturerRepository : IBaseRepository<CarManufacturer> { }
    public class CarManufacturerRepository : BaseRepository<CarManufacturer>, ICarManufacturerRepository
    {
        public CarManufacturerRepository(ApplicationDbContext db) : base(db) { }
    }

    public interface IUnitOfWork
    {
        IUserRepository Users { get; }
        ICarRepository Cars { get; }
        IBookingRepository Bookings { get; }
        IInvoiceRepository Invoices { get; }
        IInvoiceLineRepository InvoiceLines { get; }
        ICarModelRepository CarModels { get; }
        ICarManufacturerRepository CarManufacturers { get; }
        Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
        Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default);
    }

    public class UnitOfWork : IUnitOfWork
    {
        private readonly ApplicationDbContext _db;
        public UnitOfWork(ApplicationDbContext db, IUserRepository users, ICarRepository cars, IBookingRepository bookings,
            IInvoiceRepository invoices, IInvoiceLineRepository invoiceLines, ICarModelRepository carModels, ICarManufacturerRepository carManufacturers)
        {
            _db = db; Users = users; Cars = cars; Bookings = bookings; Invoices = invoices;
            InvoiceLines = invoiceLines; CarModels = carModels; CarManufacturers = carManufacturers;
        }
        public IUserRepository Users { get; }
        public ICarRepository Cars { get; }
        public IBookingRepository Bookings { get; }
        public IInvoiceRepository Invoices { get; }
        public IInvoiceLineRepository InvoiceLines { get; }
        public ICarModelRepository CarModels { get; }
        public ICarManufacturerRepository CarManufacturers { get; }
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => _db.SaveChangesAsync(cancellationToken);
        public Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default) => _db.Database.BeginTransactionAsync(cancellationToken);
    }
}
