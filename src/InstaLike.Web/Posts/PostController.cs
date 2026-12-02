using System.Threading.Tasks;
using InstaLike.Core.SharedKernel;
using InstaLike.Web.Extensions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Mocha.Mediator;

namespace InstaLike.Web.Posts
{
    public sealed class PostController : Controller
    {
        private const string MissingPost = "This post does not exist.";
        private const string MissingComment = "This comment does not exist.";

        private readonly ISender _dispatcher;

        public PostController(ISender dispatcher)
        {
            _dispatcher = dispatcher;
        }

        public IActionResult Publish()
        {
            return View(new PublishPostModel());
        }

        [HttpPost]
        public async Task<IActionResult> Publish(PublishPostModel newPost)
        {
            if (ModelState.IsValid)
            {
                var command = new PublishPostCommand(User.GetMemberID(), newPost.Text, await newPost.PictureFile!.ToByteArrayAsync());
                var commandResult = await _dispatcher.SendAsync(command);
                if (commandResult.IsSuccess)
                {
                    return RedirectToAction("Index", "Home");
                }

                ModelState.AddModelErrors(commandResult.Error);
            }

            return View(newPost);
        }

        public async Task<IActionResult> Detail(PostId id)
        {
            var postQuery = new PostDetailQuery(id, User.GetMemberID());
            var queryResult = await _dispatcher.QueryAsync(postQuery);

            return queryResult.IsSuccess ? View(queryResult.Value) : NotFound();
        }

        public async Task<IActionResult> Edit(PostId id)
        {
            var editPostQuery = new EditPostQuery(id, User.GetMemberID());
            var queryResult = await _dispatcher.QueryAsync(editPostQuery);

            if (queryResult.IsSuccess)
            {
                return View(queryResult.Value);
            }

            return queryResult.Error.Type == ErrorType.Forbidden ? Forbid() : NotFound();
        }

        [HttpPost]
        public async Task<IActionResult> Edit(EditPostModel editedPost)
        {
            if (ModelState.IsValid)
            {
                var newPictureRawBytes = editedPost.PictureFile is null ? null : await editedPost.PictureFile.ToByteArrayAsync();
                var command = new EditPostCommand(User.GetMemberID(), editedPost.PostID, editedPost.Text, newPictureRawBytes);
                var commandResult = await _dispatcher.SendAsync(command);
                if (commandResult.IsSuccess)
                {
                    return RedirectToAction("Index", "Home");
                }

                if (commandResult.Error.Type == ErrorType.Forbidden)
                {
                    return Forbid();
                }

                if (commandResult.Error.Type == ErrorType.NotFound)
                {
                    return NotFound();
                }

                ModelState.AddModelErrors(commandResult.Error);
            }

            return View(editedPost);
        }

        [HttpPost]
        public async Task<IActionResult> Delete(PostId id)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(MissingPost);
            }

            var command = new DeletePostCommand(User.GetMemberID(), id);
            var commandResult = await _dispatcher.SendAsync(command);
            if (commandResult.IsSuccess)
            {
                return RedirectToAction("Index", "Home");
            }

            return commandResult.Error.Type == ErrorType.Forbidden ? Forbid() : NotFound();
        }

        [HttpPost]
        public async Task<IActionResult> PublishComment(PublishCommentModel newComment)
        {
            if (ModelState.GetFieldValidationState(nameof(PublishCommentModel.PostID)) == ModelValidationState.Invalid)
            {
                return BadRequest(MissingPost);
            }

            var command = new PublishCommentCommand(newComment.PostID, newComment.CommentText, User.GetMemberID());
            await _dispatcher.SendAsync(command);

            return await GetPostComments(newComment.PostID);
        }

        [HttpPost]
        public async Task<IActionResult> EditComment(EditCommentModel editedComment)
        {
            if (ModelState.GetFieldValidationState(nameof(EditCommentModel.PostID)) == ModelValidationState.Invalid
                || ModelState.GetFieldValidationState(nameof(EditCommentModel.CommentID)) == ModelValidationState.Invalid)
            {
                return BadRequest(MissingComment);
            }

            var command = new EditCommentCommand(User.GetMemberID(), editedComment.PostID, editedComment.CommentID, editedComment.CommentText);
            var commandResult = await _dispatcher.SendAsync(command);

            return commandResult.IsSuccess ?
                await GetPostComments(editedComment.PostID) :
                CommentChangeFailed(commandResult.Error);
        }

        [HttpPost]
        public async Task<IActionResult> DeleteComment(DeleteCommentModel deletedComment)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(MissingComment);
            }

            var command = new DeleteCommentCommand(User.GetMemberID(), deletedComment.PostID, deletedComment.CommentID);
            var commandResult = await _dispatcher.SendAsync(command);

            return commandResult.IsSuccess ?
                await GetPostComments(deletedComment.PostID) :
                CommentChangeFailed(commandResult.Error);
        }

        [HttpPost]
        public async Task<IActionResult> Like(LikePostModel like)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(MissingPost);
            }

            var command = new LikePostCommand(like.PostID, User.GetMemberID());
            var commandResult = await _dispatcher.SendAsync(command);

            return commandResult.IsSuccess ? Ok() : BadRequest(commandResult.Error.Description);
        }

        [HttpPost]
        public async Task<IActionResult> Dislike(LikePostModel like)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(MissingPost);
            }

            var command = new DislikePostCommand(like.PostID, User.GetMemberID());
            var commandResult = await _dispatcher.SendAsync(command);

            return commandResult.IsSuccess ? Ok() : BadRequest(commandResult.Error.Description);
        }

        [HttpPost]
        public async Task<IActionResult> Autotag(IFormFile? pictureFile, PostId? postID)
        {
            var newPictureRawBytes = pictureFile is null ? null : await pictureFile.ToByteArrayAsync();
            var query = new SuggestPictureTagsQuery(User.GetMemberID(), postID, newPictureRawBytes);
            var queryResult = await _dispatcher.QueryAsync(query);

            return queryResult.IsSuccess ? Ok(queryResult.Value) : BadRequest(queryResult.Error.Description);
        }

        private async Task<IActionResult> GetPostComments(PostId postID)
        {
            var commentsQuery = new PostCommentsQuery(postID, User.GetMemberID());
            var comments = await _dispatcher.QueryAsync(commentsQuery);

            return PartialView("_CommentsPartial", comments);
        }

        private IActionResult CommentChangeFailed(Error error)
        {
            return error.Type switch
            {
                ErrorType.Forbidden => Forbid(),
                ErrorType.NotFound => NotFound(error.Description),
                _ => BadRequest(error.Description)
            };
        }
    }
}
