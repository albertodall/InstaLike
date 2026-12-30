using System.Threading;
using System.Threading.Tasks;
using InstaLike.Core.Membership;
using InstaLike.Core.SharedKernel;
using Mocha.Mediator;
using NHibernate;

namespace InstaLike.Web.Membership
{
    /// <summary>
    /// Reads the current nickname of a member, so that the own profile can redirect
    /// to its nickname URL. The nickname is not kept in the authentication cookie
    /// because the member can change it while logged in.
    /// </summary>
    public sealed class MemberNicknameQuery : IQuery<string>
    {
        public MemberId MemberID { get; }

        public MemberNicknameQuery(MemberId memberID)
        {
            MemberID = memberID;
        }
    }

    internal sealed class MemberNicknameQueryHandler : IQueryHandler<MemberNicknameQuery, string>
    {
        private readonly IStatelessSession _session;

        public MemberNicknameQueryHandler(IStatelessSession session)
        {
            _session = session;
        }

        public async ValueTask<string> HandleAsync(MemberNicknameQuery query, CancellationToken cancellationToken)
        {
            using var tx = _session.BeginTransaction();

            var nickname = await _session.QueryOver<Member>()
                .Where(m => m.ID == query.MemberID)
                .Select(m => m.Nickname.Value)
                .SingleOrDefaultAsync<string>(cancellationToken);

            await tx.CommitAsync(cancellationToken);
            return nickname;
        }
    }
}
