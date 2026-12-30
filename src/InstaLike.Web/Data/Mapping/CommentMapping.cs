using FluentNHibernate.Mapping;
using InstaLike.Core.Posts;
using InstaLike.Core.SharedKernel;
using InstaLike.Web.Data.Types;

namespace InstaLike.Web.Data.Mapping
{
    internal sealed class CommentMapping : ClassMap<Comment>
    {
        public CommentMapping()
        {
            Table("[Comment]");

            Id(p => p.ID).GeneratedBy.GuidComb();

            Component(p => p.Text, m =>
            {
                m.Map(p => p.Value).Column("Text").AnsiString(500).Not.Nullable();
            });

            Map(p => p.CommentDate)
                .Not.Nullable();

            References(p => p.Post)
                .Column("PostID");

            Map(p => p.AuthorID)
                .CustomType<TypedIdType<MemberId>>()
                .Column("MemberID")
                .Not.Nullable();
        }
    }
}
