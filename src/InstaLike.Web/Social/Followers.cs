using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using InstaLike.Core.Membership;
using InstaLike.Core.Social;
using InstaLike.Web.Data;
using Mocha.Mediator;
using NHibernate;
using NHibernate.Criterion;
using NHibernate.SqlCommand;
using Serilog;

namespace InstaLike.Web.Social
{
    public sealed class FollowersQuery : IQuery<FollowModel[]>
    {
        public string Nickname { get; }

        public FollowersQuery(string nickname)
        {
            Nickname = nickname;
        }
    }

    internal sealed class FollowersQueryHandler : IQueryHandler<FollowersQuery, FollowModel[]>
    {
        private readonly IStatelessSession _session;
        private readonly ILogger _logger;

        public FollowersQueryHandler(IStatelessSession session, ILogger logger)
        {
            _session = session;
            _logger = logger.ForContext<FollowersQuery>();
        }

        public async ValueTask<FollowModel[]> HandleAsync(FollowersQuery query, CancellationToken cancellationToken)
        {
            FollowModel[] result;

            _logger.Debug("Reading followers list for user {Nickname} with parameters {@Query}", query.Nickname, query);

            using (var tx = _session.BeginTransaction())
            {
                Follow follow = null!;
                Member followed = null!;
                Member follower = null!;

                var followersQuery = _session.QueryOver(() => follow)
                    .JoinEntityAlias(() => follower, Restrictions.EqProperty(Projections.Property(() => follower.ID), Projections.Property(() => follow.Follower.ID)), JoinType.InnerJoin)
                    .JoinEntityAlias(() => followed, Restrictions.EqProperty(Projections.Property(() => followed.ID), Projections.Property(() => follow.FollowedID)), JoinType.InnerJoin)
                    .Where(Restrictions.Eq(Projections.Property(() => followed.Nickname), query.Nickname))
                    .SelectInto(() => new FollowModel
                    {
                        Nickname = follower.Nickname,
                        ProfilePicture = follower.ProfilePicture
                    });

                result = (await followersQuery.ListAsync<FollowModel>(cancellationToken)).ToArray();
            }

            return result;
        }
    }
}
