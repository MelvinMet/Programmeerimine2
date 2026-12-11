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

namespace KooliProjekt.Application.Features.Users
{
    public class ListUsersQueryHandler : IRequestHandler<ListUsersQuery, OperationResult<PagedResult<UserListItemDto>>>
    {
        private readonly IBaseRepository<User> _repository;

        public ListUsersQueryHandler(IBaseRepository<User> repository)
        {
            _repository = repository;
        }

        public async Task<OperationResult<PagedResult<UserListItemDto>>> Handle(ListUsersQuery request, CancellationToken cancellationToken)
        {
            var result = new OperationResult<PagedResult<UserListItemDto>>();
            result.Value = await _repository.Query()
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
