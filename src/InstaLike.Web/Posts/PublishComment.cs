using System;
using System.Threading;
using System.Threading.Tasks;
using InstaLike.Core.Posts;
using InstaLike.Core.SharedKernel;
using InstaLike.Web.Data;
using Mocha.Mediator;
using NHibernate;
using Serilog;

namespace InstaLike.Web.Posts
{
    public sealed class PublishCommentModel
    {
        public required PostId PostID { get; set; }
        public string CommentText { get; set; } = string.Empty;
    }

    public sealed class PublishCommentCommand : ICommand<Result<Guid>>
    {
        public PostId PostID { get; }
        public string Text { get; }
        public MemberId UserID { get; }

        public PublishCommentCommand(PostId postID, string text, MemberId userID)
        {
            PostID = postID;
            Text = text;
            UserID = userID;
        }
    }

    internal sealed class PublishCommentCommandHandler : ICommandHandler<PublishCommentCommand, Result<Guid>>
    {
        private readonly ISession _session;
        private readonly ILogger _logger;

        public PublishCommentCommandHandler(ISession session, ILogger logger)
        {
            _session = session;
            _logger = logger.ForContext<PublishCommentCommand>();
        }

        public async ValueTask<Result<Guid>> HandleAsync(PublishCommentCommand command, CancellationToken cancellationToken)
        {
            var text = CommentText.Create(command.Text);
            if (text.IsFailure)
            {
                return Result.Failure<Guid>(text.Error);
            }

            var post = await _session.GetAsync<Post>(command.PostID, cancellationToken);
            if (post is null)
            {
                return Result.Failure<Guid>(PostErrors.NotFound(command.PostID));
            }

            var comment = post.CommentBy(command.UserID, text.Value);
            try
            {
                await _session.FlushAsync(cancellationToken);
            }
            catch (ADOException ex)
            {
                _logger.Error("Failed to save comment to post {PostID} written by user {UserID}. Error message: {ErrorMessage}",
                    command.PostID,
                    command.UserID,
                    ex.Message);

                return Result.Failure<Guid>(DataErrors.SaveFailed(ex.Message));
            }

            _logger.Information("User {UserID} wrote a new comment to post {PostID}", command.UserID, command.PostID);

            return Result.Ok(comment.ID);
        }
    }
}
