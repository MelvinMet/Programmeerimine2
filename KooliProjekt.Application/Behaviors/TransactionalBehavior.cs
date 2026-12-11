using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using KooliProjekt.Application.Data.Repositories;
using KooliProjekt.Application.Infrastructure.Results;
using MediatR;

namespace KooliProjekt.Application.Behaviors
{
    public class TransactionalBehavior<TRequest, TResponse> : 
        IPipelineBehavior<TRequest, TResponse> 
        where TRequest : ITransactional
        where TResponse : OperationResult, new()
    {
        private readonly IUnitOfWork _unitOfWork;

        public TransactionalBehavior(IUnitOfWork unitOfWork)
        { 
            _unitOfWork = unitOfWork;
        }

        public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
        {
            TResponse response = default;

            try
            {
                Debug.WriteLine("Begin transaction");
                await using var transaction = await _unitOfWork.BeginTransactionAsync(cancellationToken);

                response = await next();

                Debug.WriteLine("Commit transaction");
                await transaction.CommitAsync(cancellationToken);
            }
            catch
            {
                Debug.WriteLine("Rollback transaction");
                throw;
            }

            return response;
        }
    }
}
