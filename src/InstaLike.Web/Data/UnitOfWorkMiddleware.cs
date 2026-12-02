using System.Threading.Tasks;
using InstaLike.Core.SharedKernel;
using Microsoft.Extensions.DependencyInjection;
using Mocha.Mediator;

namespace InstaLike.Web.Data
{
    /// <summary>
    /// Runs each command in its own transaction, committed together with the domain events it raises.
    /// A failed result rolls the transaction back, unless the command is marked
    /// with <see cref="CommitOnFailureAttribute"/>.
    /// </summary>
    internal sealed class UnitOfWorkMiddleware
    {
        private readonly bool _commitFailedResult;

        private UnitOfWorkMiddleware(bool commitFailedResult)
        {
            _commitFailedResult = commitFailedResult;
        }

        public static MediatorMiddlewareConfiguration Create()
        {
            return new MediatorMiddlewareConfiguration(WrapCommands, "UnitOfWork");
        }

        private static MediatorDelegate WrapCommands(MediatorMiddlewareFactoryContext context, MediatorDelegate next)
        {
            if (!context.IsCommand() && !context.IsCommandWithResponse())
            {
                return next;
            }

            var middleware = new UnitOfWorkMiddleware(
                context.MessageType.IsDefined(typeof(CommitOnFailureAttribute), false));
            return mediatorContext => middleware.InvokeAsync(mediatorContext, next);
        }

        private async ValueTask InvokeAsync(IMediatorContext context, MediatorDelegate next)
        {
            // Mocha builds each middleware once per message type at startup, so it cannot be injected
            // with scoped services: the unit of work comes from the scope of the message being sent,
            // the same one its handlers and their session are resolved from.
            var unitOfWork = context.Services.GetRequiredService<UnitOfWork>();

            unitOfWork.Begin();
            try
            {
                await next(context);
                if (!_commitFailedResult && context.Result is IResult { IsFailure: true })
                {
                    await unitOfWork.RollbackAsync();
                }
                else
                {
                    await unitOfWork.CommitAsync(context.CancellationToken);
                }
            }
            catch
            {
                await unitOfWork.RollbackAsync();
                throw;
            }
        }
    }
}
