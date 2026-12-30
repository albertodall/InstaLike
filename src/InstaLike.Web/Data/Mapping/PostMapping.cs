using FluentNHibernate.Mapping;
using InstaLike.Core.Posts;
using InstaLike.Core.SharedKernel;
using InstaLike.Web.Data.Types;

namespace InstaLike.Web.Data.Mapping
{
    internal sealed class PostMapping : ClassMap<Post>
    {
        public PostMapping()
        {
            Table("[Post]");

            Id(p => p.ID).CustomType<TypedIdType<PostId>>().GeneratedBy.Assigned();

            Component(p => p.Text, m =>
            {
                m.Map(p => p.Value).Column("Text").AnsiString(500).Not.Nullable();
            });

            Map(p => p.PostDate)
                .Not.Nullable();

            Map(p => p.Picture)
                .CustomType<TypedIdType<PictureId>>()
                .Column("PostGuid")
                .Not.Nullable();

            Map(p => p.AuthorID)
                .CustomType<TypedIdType<MemberId>>()
                .Column("MemberID")
                .Not.Nullable();

            HasMany(p => p.Likes)
                .Access.CamelCaseField(Prefix.Underscore)
                .KeyColumn("PostID");

            HasMany(p => p.Comments)
                .Access.CamelCaseField(Prefix.Underscore)
                .KeyColumn("PostID");
        }
    }
}
