using System;
using InstaLike.Core.SharedKernel;

namespace InstaLike.Web.Posts
{
    public sealed class CommentModel
    {
        public Guid CommentID { get; set; }
        public required PostId PostID { get; set; }
        public required MemberId AuthorID { get; set; }
        public string AuthorNickName { get; set; } = string.Empty;
        public string Text { get; set; } = string.Empty;
        public DateTimeOffset CommentDate { get; set; }
        public bool CanBeEditedByCurrentUser { get; set; }
        public bool CanBeDeletedByCurrentUser { get; set; }
    }
}
