using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using KooliProjekt.Application.Data;
using KooliProjekt.Application.Dto;
using KooliProjekt.Application.Infrastructure.Paging;
using KooliProjekt.Application.Infrastructure.Results;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace KooliProjekt.Application.Features.Users
{
    public class ListUsersQueryHandler : IRequestHandler<ListUsersQuery, OperationResult<PagedResult<UserListItemDto>>>
    {
        private readonly ApplicationDbContext _dbContext;

        public ListUsersQueryHandler(ApplicationDbContext dbContext)
        {
            _dbContext = dbContext;
        }

        public async Task<OperationResult<PagedResult<UserListItemDto>>> Handle(ListUsersQuery request, CancellationToken cancellationToken)
        {
            var result = new OperationResult<PagedResult<UserListItemDto>>();
            result.Value = PagedResult<UserListItemDto>.Empty(request.PageSize);
            if (request.Id <= 0) return result;

            var query = _dbContext.Users.AsQueryable();
            if (request.Id.HasValue) query = query.Where(item => item.Id == request.Id.Value);
            if (request.HasBookings.HasValue) query = query.Where(item => item.Bookings.Any() == request.HasBookings.Value);
            if (!string.IsNullOrWhiteSpace(request.Name))
            {
                var name = request.Name.Trim();
                query = query.Where(user => user.Name.Contains(name));
            }
            if (!string.IsNullOrWhiteSpace(request.Email))
            {
                var email = request.Email.Trim();
                query = query.Where(user => user.Email.Contains(email));
            }
            if (!string.IsNullOrWhiteSpace(request.Phone))
            {
                var phone = request.Phone.Trim();
                query = query.Where(user => user.Phone.Contains(phone));
            }
            if (request.IsAdmin.HasValue) query = query.Where(user => user.IsAdmin == request.IsAdmin.Value);

            result.Value = await query
                .AsNoTracking()
                .OrderBy(item => item.Id)
                .Select(item => new UserListItemDto
                {
                    Id = item.Id,
                    Name = item.Name,
                    Email = item.Email
                })
                .GetPagedAsync(request.Page, request.PageSize, cancellationToken);

            return result;
        }
    }
}
