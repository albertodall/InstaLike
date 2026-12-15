using System;
using System.Threading;
using System.Threading.Tasks;
using InstaLike.Core.Posts;
using InstaLike.Core.SharedKernel;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Mocha.Mediator;
using NHibernate;
using Serilog;

namespace InstaLike.Web.Posts
{
    public sealed class DeleteCommentModel
    {
        public required PostId PostID { get; set; }
        [BindRequired]
        public Guid CommentID { get; set; }
    }

    public sealed class DeleteCommentCommand : ICommand<Result>
    {
        public MemberId UserID { get; }
        public PostId PostID { get; }
        public Guid CommentID { get; }

        public DeleteCommentCommand(MemberId userID, PostId postID, Guid commentID)
        {
            UserID = userID;
            PostID = postID;
            CommentID = commentID;
        }
    }

    internal sealed class DeleteCommentCommandHandler : ICommandHandler<DeleteCommentCommand, Result>
    {
        private readonly ISession _session;
        private readonly ILogger _logger;

        public DeleteCommentCommandHandler(ISession session, ILogger logger)
        {
            _session = session;
            _logger = logger.ForContext<DeleteCommentCommand>();
        }

        public async ValueTask<Result> HandleAsync(DeleteCommentCommand command, CancellationToken cancellationToken)
        {
            var post = await _session.GetAsync<Post>(command.PostID, cancellationToken);
            if (post is null)
            {
                return Result.Failure(PostErrors.NotFound(command.PostID));
            }

            var deletion = post.DeleteCommentBy(command.UserID, command.CommentID);
            if (deletion.IsFailure)
            {
                _logger.Warning("User {UserID} could not delete comment {CommentID} on post {PostID}: {ErrorCode}.",
                    command.UserID,
                    command.CommentID,
                    command.PostID,
                    deletion.Error.Code);
                return deletion;
            }

            _logger.Information("User {UserID} deleted comment {CommentID} on post {PostID}.", command.UserID, command.CommentID, command.PostID);

            return Result.Ok();
        }
    }
}
