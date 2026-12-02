using System.Threading;
using System.Threading.Tasks;
using InstaLike.Core.Posts;
using InstaLike.Core.SharedKernel;
using Mocha.Mediator;
using NHibernate;
using Serilog;

namespace InstaLike.Web.Posts
{
    public sealed class DeletePostCommand : ICommand<Result>
    {
        public MemberId UserID { get; }
        public PostId PostID { get; }

        public DeletePostCommand(MemberId userID, PostId postID)
        {
            UserID = userID;
            PostID = postID;
        }
    }

    internal sealed class DeletePostCommandHandler : ICommandHandler<DeletePostCommand, Result>
    {
        private readonly ISession _session;
        private readonly ILogger _logger;

        public DeletePostCommandHandler(ISession session, ILogger logger)
        {
            _session = session;
            _logger = logger.ForContext<DeletePostCommand>();
        }

        public async ValueTask<Result> HandleAsync(DeletePostCommand command, CancellationToken cancellationToken)
        {
            var postToDelete = await _session.GetAsync<Post>(command.PostID, cancellationToken);
            if (postToDelete is null)
            {
                return Result.Failure(PostErrors.NotFound(command.PostID));
            }

            var deletion = postToDelete.DeleteBy(command.UserID);
            if (deletion.IsFailure)
            {
                _logger.Warning("User {UserID} tried to delete post {PostID} but was not allowed to.",
                    command.UserID,
                    command.PostID);
                return deletion;
            }

            // No flush here: the unit of work flushes after the PostDeletedEvent handlers
            // have removed the rows of other contexts that reference the post.
            await _session.DeleteAsync(postToDelete, cancellationToken);

            _logger.Information("User {UserID} deleted post {PostID}.", command.UserID, command.PostID);

            return Result.Ok();
        }
    }
}
