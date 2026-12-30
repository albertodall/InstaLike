using System.Threading;
using System.Threading.Tasks;
using InstaLike.Core.Membership;
using InstaLike.Core.SharedKernel;
using InstaLike.Web.Data;
using Mocha.Mediator;
using NHibernate;

namespace InstaLike.Web.Membership
{
    public sealed class CurrentMemberModel
    {
        public string Nickname { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Surname { get; set; } = string.Empty;
        public PictureId? ProfilePicture { get; set; }
    }

    /// <summary>
    /// Reads who is logged in, to show it at the top of every page. Nickname, full name and profile picture are not kept
    /// in the authentication cookie because the member can change them while logged in.
    /// </summary>
    public sealed class CurrentMemberQuery : IQuery<CurrentMemberModel>
    {
        public MemberId MemberID { get; }

        public CurrentMemberQuery(MemberId memberID)
        {
            MemberID = memberID;
        }
    }

    internal sealed class CurrentMemberQueryHandler : IQueryHandler<CurrentMemberQuery, CurrentMemberModel>
    {
        private readonly IStatelessSession _session;

        public CurrentMemberQueryHandler(IStatelessSession session)
        {
            _session = session;
        }

        public async ValueTask<CurrentMemberModel> HandleAsync(CurrentMemberQuery query, CancellationToken cancellationToken)
        {
            using var tx = _session.BeginTransaction();

            var currentMember = await _session.QueryOver<Member>()
                .Where(m => m.ID == query.MemberID)
                .SelectInto(m => new CurrentMemberModel
                {
                    Nickname = m.Nickname.Value,
                    Name = m.FullName.Name,
                    Surname = m.FullName.Surname,
                    ProfilePicture = m.ProfilePicture
                })
                .SingleOrDefaultAsync<CurrentMemberModel>(cancellationToken);

            await tx.CommitAsync(cancellationToken);
            return currentMember;
        }
    }
}
