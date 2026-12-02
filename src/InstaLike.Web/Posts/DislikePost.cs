using System.Threading;
using System.Threading.Tasks;
using InstaLike.Core.Posts;
using InstaLike.Core.SharedKernel;
using Mocha.Mediator;
using NHibernate;
using Serilog;

namespace InstaLike.Web.Posts
{
    public sealed class DislikePostCommand : ICommand<Result>
    {
        public PostId PostID { get; }
        public MemberId UserID { get; }

        public DislikePostCommand(PostId postID, MemberId userID)
        {
            PostID = postID;
            UserID = userID;
        }
    }

    internal sealed class DislikePostCommandHandler : ICommandHandler<DislikePostCommand, Result>
    {
        private static readonly Error PostNotFound = Error.NotFound("Post.NotFound", "This post does not exist.");
        private static readonly Error LikeNotRemoved = Error.Failure("Like.NotRemoved", "Your like could not be removed. Please try again.");

        private readonly ISession _session;
        private readonly ILogger _logger;

        public DislikePostCommandHandler(ISession session, ILogger logger)
        {
            _session = session;
            _logger = logger;
        }

        public async ValueTask<Result> HandleAsync(DislikePostCommand command, CancellationToken cancellationToken)
        {
            var logger = _logger.ForContext<DislikePostCommand>();

            var post = await _session.GetAsync<Post>(command.PostID, cancellationToken);
            if (post is null)
            {
                return Result.Failure(PostNotFound);
            }

            var dislike = post.DislikeBy(command.UserID);
            if (dislike.IsFailure)
            {
                return dislike;
            }

            try
            {
                await _session.FlushAsync(cancellationToken);
            }
            catch (ADOException ex)
            {
                logger.Error("Failed to remove a 'Like' on post {PostID} by user {UserID}. Error message: {ErrorMessage}",
                    command.PostID,
                    command.UserID,
                    ex.Message);

                return Result.Failure(LikeNotRemoved);
            }

            logger.Information("User {UserID} removed a 'Like' on post {PostID}", command.UserID, command.PostID);

            return Result.Ok();
        }
    }
}
