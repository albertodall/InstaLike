using System.ComponentModel.DataAnnotations;
using System.Threading;
using System.Threading.Tasks;
using InstaLike.Core.Posts;
using InstaLike.Core.SharedKernel;
using InstaLike.Web.Data;
using InstaLike.Web.Media;
using Microsoft.AspNetCore.Mvc;
using Mocha.Mediator;
using NHibernate;
using Serilog;

namespace InstaLike.Web.Posts
{
    [Bind("PostID, Text, Picture, PictureFile")]
    public sealed class EditPostModel
    {
        public required PostId PostID { get; set; }

        [Required(ErrorMessage = "Please, write a text for the picture you're publishing.")]
        public string Text { get; set; } = string.Empty;

        public PictureId? Picture { get; set; }

        public Microsoft.AspNetCore.Http.IFormFile? PictureFile { get; set; }
    }

    public sealed class EditPostQuery : IQuery<Result<EditPostModel>>
    {
        public PostId PostID { get; }

        public MemberId CurrentUserID { get; }

        public EditPostQuery(PostId postID, MemberId currentUserID)
        {
            PostID = postID;
            CurrentUserID = currentUserID;
        }
    }

    internal sealed class EditPostQueryHandler : IQueryHandler<EditPostQuery, Result<EditPostModel>>
    {
        private readonly IStatelessSession _session;
        private readonly ILogger _logger;

        public EditPostQueryHandler(IStatelessSession session, ILogger logger)
        {
            _session = session;
            _logger = logger.ForContext<EditPostQuery>();
        }

        public async ValueTask<Result<EditPostModel>> HandleAsync(EditPostQuery query, CancellationToken cancellationToken)
        {
            _logger.Debug("User {UserID} requested to edit post {PostID} with parameters {@Query}", query.CurrentUserID, query.PostID, query);

            using (_session.BeginTransaction())
            {
                var post = await _session.GetAsync<Post>(query.PostID, cancellationToken);
                if (post is null)
                {
                    return Result.Failure<EditPostModel>(PostErrors.NotFound(query.PostID));
                }

                if (!post.CanBeEditedBy(query.CurrentUserID))
                {
                    return Result.Failure<EditPostModel>(PostErrors.EditNotAllowed);
                }

                return Result.Ok(new EditPostModel()
                {
                    PostID = post.ID,
                    Picture = post.Picture,
                    Text = post.Text
                });
            }
        }
    }

    public sealed class EditPostCommand : ICommand<Result<PostId>>
    {
        public MemberId UserID { get; }
        public PostId PostID { get; }
        public string Text { get; }
        public byte[]? NewPictureRawBytes { get; }

        public EditPostCommand(MemberId userID, PostId postID, string text, byte[]? newPictureRawBytes)
        {
            UserID = userID;
            PostID = postID;
            Text = text;
            NewPictureRawBytes = newPictureRawBytes;
        }
    }

    internal sealed class EditPostCommandHandler : ICommandHandler<EditPostCommand, Result<PostId>>
    {
        private readonly ISession _session;
        private readonly ILogger _logger;
        private readonly IPictureStore _pictureStore;

        public EditPostCommandHandler(ISession session, ILogger logger, IPictureStore pictureStore)
        {
            _session = session;
            _logger = logger.ForContext<EditPostCommand>();
            _pictureStore = pictureStore;
        }

        public async ValueTask<Result<PostId>> HandleAsync(EditPostCommand command, CancellationToken cancellationToken)
        {
            if (command.NewPictureRawBytes is { Length: 0 })
            {
                return Result.Failure<PostId>(PostErrors.PictureMissing);
            }

            var text = PostText.Create(command.Text);
            if (text.IsFailure)
            {
                return Result.Failure<PostId>(text.Error);
            }

            var postToEdit = await _session.GetAsync<Post>(command.PostID, cancellationToken);

            if (postToEdit is null)
            {
                return Result.Failure<PostId>(PostErrors.NotFound(command.PostID));
            }

            if (!postToEdit.CanBeEditedBy(command.UserID))
            {
                _logger.Warning("User {UserID} tried to edit post {PostID} but was not allowed to.",
                    command.UserID,
                    command.PostID);
                return Result.Failure<PostId>(PostErrors.EditNotAllowed);
            }

            postToEdit.UpdateText(text.Value);
            if (command.NewPictureRawBytes is not null)
            {
                var picture = JpegPicture.Normalize(command.NewPictureRawBytes, PictureSizes.Post);
                if (picture.IsFailure)
                {
                    return Result.Failure<PostId>(PostErrors.PictureUnsupported);
                }

                var uploadedPicture = await _pictureStore.SaveAsync(PictureContainers.Posts, picture.Value, cancellationToken);
                postToEdit.UpdatePicture(uploadedPicture);
            }

            try
            {
                await _session.FlushAsync(cancellationToken);
            }
            catch (ADOException ex)
            {
                _logger.Error("Failed to edit post {PostID} for user {UserID}. Error message: {ErrorMessage}",
                    command.PostID,
                    command.UserID,
                    ex.Message);

                return Result.Failure<PostId>(DataErrors.SaveFailed(ex.Message));
            }

            _logger.Information("User {UserID} edited post {PostID}.", command.UserID, command.PostID);

            return Result.Ok(postToEdit.ID);
        }
    }
}
