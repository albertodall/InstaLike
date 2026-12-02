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
    public sealed class FollowCommand : ICommand<Result>
    {
        public MemberId FollowerID { get; }
        public string FollowedNickname { get; }

        public FollowCommand(MemberId followerID, string followedNickname)
        {
            FollowerID = followerID;
            FollowedNickname = followedNickname;
        }
    }

    internal sealed class FollowCommandHandler : ICommandHandler<FollowCommand, Result>
    {
        private readonly ISession _session;
        private readonly ILogger _logger;

        public FollowCommandHandler(ISession session, ILogger logger)
        {
            _session = session;
            _logger = logger.ForContext<FollowCommand>();
        }

        public async ValueTask<Result> HandleAsync(FollowCommand command, CancellationToken cancellationToken)
        {
            var followedID = await _session.QueryOver<Member>()
                .Where(Restrictions.Eq("Nickname", command.FollowedNickname))
                .Select(u => u.ID)
                .SingleOrDefaultAsync<MemberId?>(cancellationToken);
            if (followedID is null)
            {
                return Result.Failure(MemberErrors.NotFound(command.FollowedNickname));
            }

            var follower = await _session.GetAsync<Follower>(command.FollowerID, cancellationToken);
            var isFirstFollow = follower is null;
            follower ??= new Follower(command.FollowerID);

            var result = follower.Follow(followedID);
            if (result.IsFailure)
            {
                _logger.Warning("Member {MemberID} could not follow [{FollowedNickname}({FollowedMemberID})]: {Error}",
                    command.FollowerID,
                    command.FollowedNickname,
                    followedID,
                    result.Error.Description);

                return result;
            }

            if (isFirstFollow)
            {
                await _session.SaveAsync(follower, cancellationToken);
            }

            _logger.Information("Member {MemberID} started following [{FollowedNickname}({FollowedMemberID})]",
                command.FollowerID,
                command.FollowedNickname,
                followedID);

            return Result.Ok();
        }
    }
}
