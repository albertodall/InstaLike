using System.Threading;
using System.Threading.Tasks;
using InstaLike.Core.Posts;
using InstaLike.Core.SharedKernel;
using InstaLike.Web.Data;
using MediatR;
using NHibernate;
using Serilog;

namespace InstaLike.Web.Posts
{
    public sealed class LikePostModel
    {
        public required PostId PostID { get; set; }
    }

    public sealed class LikePostCommand : ICommand<Result>
    {
        public PostId PostID { get; }
        public MemberId UserID { get; }

        public LikePostCommand(PostId postID, MemberId userID)
        {
            PostID = postID;
            UserID = userID;
        }
    }

    internal sealed class LikePostCommandHandler : IRequestHandler<LikePostCommand, Result>
    {
        private static readonly Error PostNotFound = Error.NotFound("Post.NotFound", "This post does not exist.");
        private static readonly Error LikeNotSaved = Error.Failure("Like.NotSaved", "Your like could not be saved. Please try again.");

        private readonly ISession _session;
        private readonly ILogger _logger;

        public LikePostCommandHandler(ISession session, ILogger logger)
        {
            _session = session;
            _logger = logger;
        }

        public async Task<Result> Handle(LikePostCommand request, CancellationToken cancellationToken)
        {
            var logger = _logger.ForContext<LikePostCommand>();

            var post = await _session.GetAsync<Post>(request.PostID, cancellationToken);
            if (post is null)
            {
                return Result.Failure(PostNotFound);
            }

            var like = post.LikeBy(request.UserID);
            if (like.IsFailure)
            {
                return like;
            }

            try
            {
                await _session.FlushAsync(cancellationToken);
            }
            catch (ADOException ex)
            {
                logger.Error("Failed to put a 'Like' on post {PostID} by user {UserID}. Error message: {ErrorMessage}",
                    request.PostID,
                    request.UserID,
                    ex.Message);

                return Result.Failure(LikeNotSaved);
            }

            logger.Information("User {UserID} put a 'Like' on post {PostID}", request.UserID, request.PostID);

            return Result.Ok();
        }
    }
}
