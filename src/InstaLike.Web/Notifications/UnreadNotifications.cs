using System.Threading;
using System.Threading.Tasks;
using InstaLike.Core.Notifications;
using InstaLike.Core.SharedKernel;
using Mocha.Mediator;
using NHibernate;
using Serilog;

namespace InstaLike.Web.Notifications
{
    public sealed class UnreadNotificationsQuery : IQuery<int>
    {
        public MemberId UserID { get; }

        public UnreadNotificationsQuery(MemberId userID)
        {
            UserID = userID;
        }
    }

    internal sealed class UnreadNotificationsQueryHandler : IQueryHandler<UnreadNotificationsQuery, int>
    {
        private readonly IStatelessSession _session;
        private readonly ILogger _logger;

        public UnreadNotificationsQueryHandler(IStatelessSession session, ILogger logger)
        {
            _session = session;
            _logger = logger.ForContext<UnreadNotificationsQuery>();
        }

        public async ValueTask<int> HandleAsync(UnreadNotificationsQuery query, CancellationToken cancellationToken)
        {
            int unreadNotifications;

            _logger.Debug("Counting unread notifications for user {UserID}", query.UserID);

            using (var tx = _session.BeginTransaction())
            {
                var countQuery = _session.QueryOver<Notification>()
                    .Where(n => n.RecipientID == query.UserID).AndNot(n => n.HasBeenReadByRecipient);

                unreadNotifications = await countQuery.RowCountAsync(cancellationToken);

                await tx.CommitAsync(cancellationToken);
            }

            _logger.Debug("User {UserID} has {UnreadNotifications} unread notifications", query.UserID, unreadNotifications);

            return unreadNotifications;
        }
    }
}
