using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using InstaLike.Core.Membership;
using InstaLike.Core.Posts;
using InstaLike.Core.SharedKernel;
using InstaLike.Web.Data;
using Mocha.Mediator;
using NHibernate;
using NHibernate.Criterion;
using NHibernate.SqlCommand;
using Serilog;

namespace InstaLike.Web.Posts
{
    public sealed class PostCommentsQuery : IQuery<CommentModel[]>
    {
        public PostId PostID { get; }
        public MemberId CurrentUserID { get; }

        public PostCommentsQuery(PostId postID, MemberId currentUserID)
        {
            PostID = postID;
            CurrentUserID = currentUserID;
        }
    }

    internal sealed class PostCommentsQueryHandler : IQueryHandler<PostCommentsQuery, CommentModel[]>
    {
        private readonly IStatelessSession _session;
        private readonly ILogger _logger;

        public PostCommentsQueryHandler(IStatelessSession session, ILogger logger)
        {
            _session = session;
            _logger = logger;
        }

        public async ValueTask<CommentModel[]> HandleAsync(PostCommentsQuery query, CancellationToken cancellationToken)
        {
            CommentModel[] result;

            _logger.Debug("Reading comments list for post {PostID} with parameters {@Query}", query.PostID, query);

            using (var tx = _session.BeginTransaction())
            {
                var postQuery = _session.QueryOver<Post>()
                    .Where(p => p.ID == query.PostID)
                    .FutureValue();

                Comment commentEntity = null!;
                Member commentAuthor = null!;
                var commentsQuery = _session.QueryOver(() => commentEntity)
                    .JoinEntityAlias(() => commentAuthor, Restrictions.EqProperty(Projections.Property(() => commentAuthor.ID), Projections.Property(() => commentEntity.AuthorID)), JoinType.InnerJoin)
                    .Where(() => commentEntity.Post.ID == query.PostID)
                    .OrderBy(() => commentEntity.CommentDate).Asc
                    .ThenBy(() => commentEntity.ID).Asc
                    .SelectInto(() => new CommentModel
                    {
                        CommentID = commentEntity.ID,
                        PostID = commentEntity.Post.ID,
                        AuthorID = commentEntity.AuthorID,
                        AuthorNickName = commentAuthor.Nickname.Value,
                        Text = commentEntity.Text.Value,
                        CommentDate = commentEntity.CommentDate
                    })
                    .Future<CommentModel>();

                var post = await postQuery.GetValueAsync(cancellationToken);
                if (post is null)
                {
                    return [];
                }

                result = commentsQuery.ToArray();
                foreach (var comment in result)
                {
                    comment.CanBeEditedByCurrentUser = post.CanCommentBeEditedBy(query.CurrentUserID, comment.AuthorID);
                    comment.CanBeDeletedByCurrentUser = post.CanCommentBeDeletedBy(query.CurrentUserID, comment.AuthorID);
                }
            }

            return result;
        }
    }
}
