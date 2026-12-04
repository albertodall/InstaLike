using System.Threading;
using System.Threading.Tasks;
using InstaLike.Core.Membership;
using InstaLike.Core.SharedKernel;
using InstaLike.Web.Data;
using InstaLike.Web.Media;
using Mocha.Mediator;
using NHibernate;
using NHibernate.Criterion;
using Serilog;

namespace InstaLike.Web.Membership
{
    public record EditMemberProfileModel
    {
        public string Nickname { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string Surname { get; set; } = string.Empty;
        public string Bio { get; set; } = string.Empty;
        public PictureId? ProfilePicture { get; set; }
    }

    public sealed class EditMemberProfileQuery : IQuery<EditMemberProfileModel>
    {
        public MemberId MemberID { get; }

        public EditMemberProfileQuery(MemberId memberID)
        {
            MemberID = memberID;
        }
    }

    internal sealed class EditMemberProfileQueryHandler : IQueryHandler<EditMemberProfileQuery, EditMemberProfileModel>
    {
        private readonly IStatelessSession _session;
        private readonly ILogger _logger;

        public EditMemberProfileQueryHandler(IStatelessSession session, ILogger logger)
        {
            _session = session;
            _logger = logger.ForContext<EditMemberProfileQuery>();
        }

        public async ValueTask<EditMemberProfileModel> HandleAsync(EditMemberProfileQuery query, CancellationToken cancellationToken)
        {
            EditMemberProfileModel result;

            _logger.Information("Reading member details of member {MemberID} with parameters {@Query}", query.MemberID, query);

            using (var tx = _session.BeginTransaction())
            {
                result = await _session.QueryOver<Member>()
                    .Where(m => m.ID == query.MemberID)
                    .SelectInto(m => new EditMemberProfileModel
                    {
                        Nickname = m.Nickname,
                        Name = m.FullName.Name,
                        Surname = m.FullName.Surname,
                        Bio = m.Biography,
                        ProfilePicture = m.ProfilePicture
                    })
                    .SingleOrDefaultAsync<EditMemberProfileModel>(cancellationToken);

                await tx.CommitAsync(cancellationToken);
            }

            return result;
        }
    }

    public sealed class EditMemberProfileCommand : ICommand<Result>
    {
        public MemberId MemberID { get; }
        public string Nickname { get; }
        public string Name { get; }
        public string Surname { get; }
        public string Bio { get; }
        /// <summary>The new profile picture, or <see langword="null"/> to keep the current one.</summary>
        public byte[]? ProfilePicture { get; }

        public EditMemberProfileCommand(MemberId memberID, string nickname, string name, string surname, string bio, byte[]? profilePicture)
        {
            MemberID = memberID;
            Nickname = nickname;
            Name = name;
            Surname = surname;
            Bio = bio;
            ProfilePicture = profilePicture;
        }
    }

    internal sealed class EditMemberProfileCommandHandler : ICommandHandler<EditMemberProfileCommand, Result>
    {
        private readonly ISession _session;
        private readonly ILogger _logger;
        private readonly IPictureStore _pictureStore;

        public EditMemberProfileCommandHandler(ISession session, ILogger logger, IPictureStore pictureStore)
        {
            _session = session;
            _logger = logger.ForContext<EditMemberProfileCommand>();
            _pictureStore = pictureStore;
        }

        public async ValueTask<Result> HandleAsync(EditMemberProfileCommand command, CancellationToken cancellationToken)
        {
            var nicknameValidationResult = Nickname.Create(command.Nickname);
            var fullNameValidationResult = FullName.Create(command.Name, command.Surname);

            var validationResult = Result.Combine(nicknameValidationResult, fullNameValidationResult);
            if (validationResult.IsFailure)
            {
                _logger.Warning("Tried to update the profile of member [{Nickname}({MemberID})] but some data were not valid: {WarningMessage}",
                    command.Nickname,
                    command.MemberID,
                    validationResult.Error.Description);
                return Result.Failure(validationResult.Error);
            }

            var availabilityResult = await CheckNicknameAvailabilityAsync(command.MemberID, nicknameValidationResult.Value, cancellationToken);
            if (availabilityResult.IsFailure)
            {
                _logger.Warning("Tried to update the profile of member [{Nickname}({MemberID})] but some data were already in use: {WarningMessage}",
                    command.Nickname,
                    command.MemberID,
                    availabilityResult.Error.Description);
                return availabilityResult;
            }

            var memberToUpdate = await _session.GetAsync<Member>(command.MemberID, cancellationToken);
            memberToUpdate.ChangeNickname(nicknameValidationResult.Value);
            memberToUpdate.ChangeFullName(fullNameValidationResult.Value);
            memberToUpdate.UpdateBiography(command.Bio);
            if (command.ProfilePicture is { Length: > 0 })
            {
                var picture = JpegPicture.Normalize(command.ProfilePicture, PictureSizes.ProfilePicture);
                if (picture.IsFailure)
                {
                    return Result.Failure(MemberErrors.ProfilePictureUnsupported);
                }

                var uploadedPicture = await _pictureStore.SaveAsync(PictureContainers.Profiles, picture.Value, cancellationToken);
                memberToUpdate.SetProfilePicture(uploadedPicture);
            }

            try
            {
                await _session.FlushAsync(cancellationToken);
            }
            catch (ADOException ex)
            {
                _logger.Error("Error updating the profile of member [{Nickname}({MemberID})]. Error message: {ErrorMessage}",
                    command.Nickname,
                    command.MemberID,
                    ex.Message);

                return Result.Failure(DataErrors.SaveFailed(ex.Message));
            }

            _logger.Information("Successfully updated the profile of member [{Nickname}({MemberID})]",
                command.Nickname,
                command.MemberID);

            return Result.Ok();
        }

        private async Task<Result> CheckNicknameAvailabilityAsync(MemberId memberID, Nickname nickname, CancellationToken cancellationToken)
        {
            var otherMembersWithNickname = await _session.QueryOver<Member>()
                .Where(Restrictions.Eq("Nickname", nickname.Value))
                .And(m => m.ID != memberID)
                .RowCountAsync(cancellationToken);

            return Result.FailureIf(otherMembersWithNickname > 0, MemberErrors.NicknameTaken);
        }
    }
}
