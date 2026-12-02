using System.Threading;
using System.Threading.Tasks;
using InstaLike.Core.Accounts;
using InstaLike.Core.SharedKernel;
using Mocha.Mediator;
using NHibernate;
using Serilog;

namespace InstaLike.Web.Accounts
{
    public sealed class LogOutCommand : ICommand<Result>
    {
        public AccountId AccountID { get; }

        public LogOutCommand(AccountId accountID)
        {
            AccountID = accountID;
        }
    }

    internal sealed class LogOutCommandHandler : ICommandHandler<LogOutCommand, Result>
    {
        private readonly ISession _session;

        public LogOutCommandHandler(ISession session)
        {
            _session = session;
        }

        public async ValueTask<Result> HandleAsync(LogOutCommand command, CancellationToken cancellationToken)
        {
            var account = await _session.GetAsync<Account>(command.AccountID, cancellationToken);
            if (account is null)
            {
                return Result.Failure(AccountErrors.NotFound(command.AccountID));
            }

            account.LogOut();
            return Result.Ok();
        }
    }

    internal sealed class AccountLoggedOutEventHandler : INotificationHandler<AccountLoggedOutEvent>
    {
        private readonly ISession _session;
        private readonly ILogger _logger;

        public AccountLoggedOutEventHandler(ISession session, ILogger logger)
        {
            _session = session;
            _logger = logger.ForContext<AccountLoggedOutEvent>();
        }

        public async ValueTask HandleAsync(AccountLoggedOutEvent notification, CancellationToken cancellationToken)
        {
            var account = await _session.GetAsync<Account>(notification.AccountID, cancellationToken);
            _logger.Information("Account [{Username}({AccountID})] has just logged out.", account?.Username, notification.AccountID);
        }
    }
}
