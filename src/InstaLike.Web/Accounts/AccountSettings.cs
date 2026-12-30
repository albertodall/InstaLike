using System.Threading;
using System.Threading.Tasks;
using InstaLike.Core.Accounts;
using Mocha.Mediator;
using NHibernate;

namespace InstaLike.Web.Accounts
{
    public sealed class AccountSettingsModel
    {
        public ChangeEmailModel ChangeEmail { get; set; } = new();
        public ChangePasswordModel ChangePassword { get; set; } = new();
    }

    public sealed class AccountEmailQuery : IQuery<string>
    {
        public AccountId AccountID { get; }

        public AccountEmailQuery(AccountId accountID)
        {
            AccountID = accountID;
        }
    }

    internal sealed class AccountEmailQueryHandler : IQueryHandler<AccountEmailQuery, string>
    {
        private readonly IStatelessSession _session;

        public AccountEmailQueryHandler(IStatelessSession session)
        {
            _session = session;
        }

        public async ValueTask<string> HandleAsync(AccountEmailQuery query, CancellationToken cancellationToken)
        {
            using var tx = _session.BeginTransaction();

            var email = await _session.QueryOver<Account>()
                .Where(a => a.ID == query.AccountID)
                .Select(a => a.Email.Value)
                .SingleOrDefaultAsync<string>(cancellationToken);

            await tx.CommitAsync(cancellationToken);
            return email;
        }
    }
}
