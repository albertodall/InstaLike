using System.Threading;
using System.Threading.Tasks;
using InstaLike.Core.Notifications;
using InstaLike.Core.Posts;
using Mocha.Mediator;
using NHibernate;

namespace InstaLike.Web.Notifications
{
    internal sealed class CommentPublishedEventHandler : INotificationHandler<CommentPublishedEvent>
    {
        private readonly ISession _session;

        public CommentPublishedEventHandler(ISession session)
        {
            _session = session;
        }

        public async ValueTask HandleAsync(CommentPublishedEvent notification, CancellationToken cancellationToken)
        {
            if (notification.CommentAuthorID == notification.PostAuthorID)
            {
                return;
            }

            await _session.SaveAsync(
                Notification.PostCommented(
                    notification.CommentAuthorID,
                    notification.PostAuthorID,
                    notification.PostID),
                cancellationToken);
        }
    }
}
