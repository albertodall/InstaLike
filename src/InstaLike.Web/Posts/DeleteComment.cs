using System;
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
    public sealed class DeleteCommentModel
    {
        public required PostId PostID { get; set; }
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

    internal sealed class DeleteCommentCommandHandler : IRequestHandler<DeleteCommentCommand, Result>
    {
        private readonly ISession _session;
        private readonly ILogger _logger;

        public DeleteCommentCommandHandler(ISession session, ILogger logger)
        {
            _session = session;
            _logger = logger.ForContext<DeleteCommentCommand>();
        }

        public async Task<Result> Handle(DeleteCommentCommand request, CancellationToken cancellationToken)
        {
            var post = await _session.GetAsync<Post>(request.PostID, cancellationToken);
            if (post is null)
            {
                return Result.Failure(PostErrors.NotFound(request.PostID));
            }

            var deletion = post.DeleteCommentBy(request.UserID, request.CommentID);
            if (deletion.IsFailure)
            {
                _logger.Warning("User {UserID} could not delete comment {CommentID} on post {PostID}: {ErrorCode}.",
                    request.UserID,
                    request.CommentID,
                    request.PostID,
                    deletion.Error.Code);
                return deletion;
            }

            _logger.Information("User {UserID} deleted comment {CommentID} on post {PostID}.", request.UserID, request.CommentID, request.PostID);

            return Result.Ok();
        }
    }
}
