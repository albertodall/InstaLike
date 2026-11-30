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
    public sealed class EditCommentModel
    {
        public required PostId PostID { get; set; }
        public Guid CommentID { get; set; }
        public string CommentText { get; set; } = string.Empty;
    }

    public sealed class EditCommentCommand : ICommand<Result>
    {
        public MemberId UserID { get; }
        public PostId PostID { get; }
        public Guid CommentID { get; }
        public string Text { get; }

        public EditCommentCommand(MemberId userID, PostId postID, Guid commentID, string text)
        {
            UserID = userID;
            PostID = postID;
            CommentID = commentID;
            Text = text;
        }
    }

    internal sealed class EditCommentCommandHandler : IRequestHandler<EditCommentCommand, Result>
    {
        private readonly ISession _session;
        private readonly ILogger _logger;

        public EditCommentCommandHandler(ISession session, ILogger logger)
        {
            _session = session;
            _logger = logger.ForContext<EditCommentCommand>();
        }

        public async Task<Result> Handle(EditCommentCommand request, CancellationToken cancellationToken)
        {
            var text = CommentText.Create(request.Text);
            if (text.IsFailure)
            {
                return Result.Failure(text.Error);
            }

            var post = await _session.GetAsync<Post>(request.PostID, cancellationToken);
            if (post is null)
            {
                return Result.Failure(PostErrors.NotFound(request.PostID));
            }

            var edit = post.EditCommentBy(request.UserID, request.CommentID, text.Value);
            if (edit.IsFailure)
            {
                _logger.Warning("User {UserID} could not edit comment {CommentID} on post {PostID}: {ErrorCode}.",
                    request.UserID,
                    request.CommentID,
                    request.PostID,
                    edit.Error.Code);
                return edit;
            }

            try
            {
                await _session.FlushAsync(cancellationToken);
            }
            catch (ADOException ex)
            {
                _logger.Error("Failed to edit comment {CommentID} on post {PostID} for user {UserID}. Error message: {ErrorMessage}",
                    request.CommentID,
                    request.PostID,
                    request.UserID,
                    ex.Message);

                return Result.Failure(DataErrors.SaveFailed(ex.Message));
            }

            _logger.Information("User {UserID} edited comment {CommentID} on post {PostID}.", request.UserID, request.CommentID, request.PostID);

            return Result.Ok();
        }
    }
}
