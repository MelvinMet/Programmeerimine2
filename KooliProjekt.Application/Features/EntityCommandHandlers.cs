using System.Threading;
using System.Threading.Tasks;
using KooliProjekt.Application.Data.Repositories;
using KooliProjekt.Application.Infrastructure.Results;
using MediatR;

namespace KooliProjekt.Application.Features
{
    public abstract class SaveEntityCommandHandler<TCommand, TEntity> : IRequestHandler<TCommand, OperationResult>
        where TCommand : IRequest<OperationResult>
        where TEntity : class, new()
    {
        private readonly IBaseRepository<TEntity> _repository;
        private readonly IUnitOfWork _unitOfWork;

        protected SaveEntityCommandHandler(IBaseRepository<TEntity> repository, IUnitOfWork unitOfWork) { _repository = repository; _unitOfWork = unitOfWork; }

        protected abstract int GetId(TCommand command);

        public async Task<OperationResult> Handle(TCommand request, CancellationToken cancellationToken)
        {
            var id = GetId(request);
            var entity = id == 0 ? new TEntity() : await _repository.GetByIdAsync(id, cancellationToken);
            if (entity == null)
            {
                return new OperationResult().AddPropertyError("Id", $"Cannot find {typeof(TEntity).Name} with ID {id}");
            }

            if (id == 0)
            {
                await _repository.AddAsync(entity, cancellationToken);
            }

            _repository.SetValues(entity, request);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return new OperationResult();
        }
    }

    public abstract class DeleteEntityCommandHandler<TCommand, TEntity> : IRequestHandler<TCommand, OperationResult>
        where TCommand : IRequest<OperationResult>
        where TEntity : class
    {
        private readonly IBaseRepository<TEntity> _repository;
        private readonly IUnitOfWork _unitOfWork;

        protected DeleteEntityCommandHandler(IBaseRepository<TEntity> repository, IUnitOfWork unitOfWork) { _repository = repository; _unitOfWork = unitOfWork; }

        protected abstract int GetId(TCommand command);

        public async Task<OperationResult> Handle(TCommand request, CancellationToken cancellationToken)
        {
            await _repository.DeleteAsync(GetId(request), cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return new OperationResult();
        }
    }
}
