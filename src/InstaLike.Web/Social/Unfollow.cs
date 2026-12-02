using System.Threading;
using System.Threading.Tasks;
using InstaLike.Core.Membership;
using InstaLike.Core.SharedKernel;
using InstaLike.Core.Social;
using Mocha.Mediator;
using NHibernate;
using NHibernate.Criterion;
using Serilog;

namespace InstaLike.Web.Social
{
    public sealed class UnfollowCommand : ICommand<Result>
    {
        public MemberId FollowerID { get; }
        public string UnfollowedNickname { get; }

        public UnfollowCommand(MemberId followerID, string unfollowedNickname)
        {
            FollowerID = followerID;
            UnfollowedNickname = unfollowedNickname;
        }
    }

    internal sealed class UnfollowCommandHandler : ICommandHandler<UnfollowCommand, Result>
    {
        private readonly ISession _session;
        private readonly ILogger _logger;

        public UnfollowCommandHandler(ISession session, ILogger logger)
        {
            _session = session;
            _logger = logger.ForContext<UnfollowCommand>();
        }

        public async ValueTask<Result> HandleAsync(UnfollowCommand command, CancellationToken cancellationToken)
        {
            var unfollowedID = await _session.QueryOver<Member>()
                .Where(Restrictions.Eq("Nickname", command.UnfollowedNickname))
                .Select(u => u.ID)
                .SingleOrDefaultAsync<MemberId?>(cancellationToken);
            if (unfollowedID is null)
            {
                return Result.Failure(MemberErrors.NotFound(command.UnfollowedNickname));
            }

            var follower = await _session.GetAsync<Follower>(command.FollowerID, cancellationToken);
            var result = follower?.Unfollow(unfollowedID) ?? Result.Failure(FollowerErrors.NotFollowing);
            if (result.IsFailure)
            {
                _logger.Warning("Member {MemberID} could not unfollow [{UnfollowedNickname}({UnfollowedMemberID})]: {Error}",
                    command.FollowerID,
                    command.UnfollowedNickname,
                    unfollowedID,
                    result.Error.Description);

                return result;
            }

            _logger.Information("Member {MemberID} stopped following [{UnfollowedNickname}({UnfollowedMemberID})]",
                command.FollowerID,
                command.UnfollowedNickname,
                unfollowedID);

            return Result.Ok();
        }
    }
}
