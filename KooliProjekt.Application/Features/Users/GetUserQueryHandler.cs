using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using KooliProjekt.Application.Data;
using KooliProjekt.Application.Data.Repositories;
using KooliProjekt.Application.Dto;
using KooliProjekt.Application.Infrastructure.Results;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace KooliProjekt.Application.Features.Users
{
    public class GetUserQueryHandler : IRequestHandler<GetUserQuery, OperationResult<UserDto>>
    {
        private readonly IBaseRepository<User> _repository;

        public GetUserQueryHandler(IBaseRepository<User> repository)
        {
            _repository = repository;
        }

        public async Task<OperationResult<UserDto>> Handle(GetUserQuery request, CancellationToken cancellationToken)
        {
            var result = new OperationResult<UserDto>();
            result.Value = await _repository.Query()
                .AsNoTracking()
                .Where(item => item.Id == request.Id)
                .Select(item => new UserDto
                {
                    Id = item.Id,
                    Name = item.Name,
                    Email = item.Email,
                    Phone = item.Phone
                })
                .FirstOrDefaultAsync(cancellationToken);

            return result;
        }
    }
}
