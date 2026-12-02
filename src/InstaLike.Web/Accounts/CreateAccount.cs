using System.Threading;
using System.Threading.Tasks;
using InstaLike.Core.Accounts;
using InstaLike.Core.Membership;
using Mocha.Mediator;
using NHibernate;

namespace InstaLike.Web.Accounts
{
    /// <summary>
    /// Creates the account a new member logs in with, in the same transaction that registers the member.
    /// </summary>
    internal sealed class MemberRegisteredEventHandler : INotificationHandler<MemberRegisteredEvent>
    {
        private readonly ISession _session;

        public MemberRegisteredEventHandler(ISession session)
        {
            _session = session;
        }

        public async ValueTask HandleAsync(MemberRegisteredEvent notification, CancellationToken cancellationToken)
        {
            await _session.SaveAsync(
                Account.Create(
                    notification.MemberID,
                    notification.Username,
                    notification.Password,
                    notification.Email),
                cancellationToken);
        }
    }
}
