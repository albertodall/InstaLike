using System.Threading;
using System.Threading.Tasks;
using InstaLike.Core.Notifications;
using InstaLike.Core.Posts;
using Mocha.Mediator;
using NHibernate;

namespace InstaLike.Web.Notifications
{
    internal sealed class PostLikedEventHandler : INotificationHandler<PostLikedEvent>
    {
        private readonly ISession _session;

        public PostLikedEventHandler(ISession session)
        {
            _session = session;
        }

        public async ValueTask HandleAsync(PostLikedEvent notification, CancellationToken cancellationToken)
        {
            await _session.SaveAsync(
                Notification.PostLiked(
                    notification.LikerID,
                    notification.PostAuthorID,
                    notification.PostID),
                cancellationToken);
        }
    }
}
