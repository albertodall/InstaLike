using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using InstaLike.Core.Notifications;
using InstaLike.Core.SharedKernel;
using Mocha.Mediator;
using NHibernate;
using NHibernate.Criterion;
using Serilog;

namespace InstaLike.Web.Notifications
{
    public sealed class MarkNotificationsReadCommand : ICommand<int>
    {
        public MemberId RecipientID { get; }
        public IReadOnlyCollection<Guid> NotificationIDs { get; }

        public MarkNotificationsReadCommand(MemberId recipientID, IReadOnlyCollection<Guid> notificationIDs)
        {
            RecipientID = recipientID;
            NotificationIDs = notificationIDs;
        }
    }

    internal sealed class MarkNotificationsReadCommandHandler : ICommandHandler<MarkNotificationsReadCommand, int>
    {
        private readonly ISession _session;
        private readonly ILogger _logger;

        public MarkNotificationsReadCommandHandler(ISession session, ILogger logger)
        {
            _session = session;
            _logger = logger.ForContext<MarkNotificationsReadCommand>();
        }

        public async ValueTask<int> HandleAsync(MarkNotificationsReadCommand command, CancellationToken cancellationToken)
        {
            if (command.NotificationIDs.Count == 0)
            {
                return 0;
            }

            var unreadNotifications = await _session.QueryOver<Notification>()
                .Where(n => n.RecipientID == command.RecipientID)
                    .AndNot(n => n.HasBeenReadByRecipient)
                    .AndRestrictionOn(n => n.ID)
                        .IsIn([.. command.NotificationIDs.Select(NotificationId.From)])
                .ListAsync(cancellationToken);

            foreach (var notification in unreadNotifications)
            {
                notification.MarkAsRead();
            }

            if (unreadNotifications.Count > 0)
            {
                _logger.Information("Member {MemberID} marked {ReadNotifications} notifications as read.",
                    command.RecipientID,
                    unreadNotifications.Count);
            }

            return unreadNotifications.Count;
        }
    }
}
