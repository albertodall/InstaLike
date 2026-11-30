using System;
using InstaLike.Core.SharedKernel;

namespace InstaLike.Core.Posts
{
    /// <summary>
    /// Represents a comment on a post.
    /// </summary>
    public class Comment : EntityBase<Guid>
    {
#pragma warning disable CS8618
        protected Comment() { }
#pragma warning restore CS8618

        internal Comment(Post post, MemberId authorID, CommentText text)
            : this()
        {
            Post = post;
            AuthorID = authorID;
            _text = text;
            CommentDate = DateTimeOffset.UtcNow;
        }

        public virtual Post Post { get; protected set; }

        public virtual MemberId AuthorID { get; protected set; }

        private string _text;
        public virtual CommentText Text => (CommentText)_text;

        public virtual DateTimeOffset CommentDate { get; protected set; }

        protected internal virtual void UpdateText(CommentText text)
        {
            _text = text.Value;
        }
    }
}
