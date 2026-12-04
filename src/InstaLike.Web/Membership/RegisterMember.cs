using System.ComponentModel.DataAnnotations;
using System.Threading;
using System.Threading.Tasks;
using InstaLike.Core.Accounts;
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
    public sealed class RegisterMemberModel
    {
        [Required(ErrorMessage = "Nickname not specified.")]
        [Display(Name = "Nickname")]
        public string Nickname { get; set; } = string.Empty;

        [Required(ErrorMessage = "Name not specified.")]
        [Display(Name = "Name")]
        public string Name { get; set; } = string.Empty;

        [Display(Name = "Surname")]
        [DisplayFormat(ConvertEmptyStringToNull = false)]
        public string Surname { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password cannot be empty.")]
        [Display(Name = "Password")]
        [DataType(DataType.Password)]
        [StringLength(64, ErrorMessage = "Password should be at least {2} characters long.", MinimumLength = 6)]
        public string Password { get; set; } = string.Empty;

        [Required]
        [Display(Name = "Confirm password")]
        [DataType(DataType.Password)]
        [Compare("Password", ErrorMessage = "Password and confirmation password don't match.")]
        public string ConfirmPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "E-Mail address not specified.")]
        [Display(Name = "E-Mail")]
        [DataType(DataType.EmailAddress, ErrorMessage = "E-Mail address not valid.")]
        public string Email { get; set; } = string.Empty;

        [Display(Name = "Bio")]
        [DisplayFormat(ConvertEmptyStringToNull = false)]
        public string Biography { get; set; } = string.Empty;
    }

    public sealed class RegisterMemberCommand : ICommand<Result<MemberId>>
    {
        public string Nickname { get; }
        public string Name { get; }
        public string Surname { get; }
        public string Password { get; }
        public string Email { get; }
        public string Biography { get; }
        public byte[]? ProfilePicture { get; }

        public RegisterMemberCommand(string nickname, string name, string surname, string password, string email, string biography, byte[]? profilePicture)
        {
            Nickname = nickname;
            Name = name;
            Surname = surname;
            Password = password;
            Email = email;
            Biography = biography;
            ProfilePicture = profilePicture;
        }
    }

    internal sealed class RegisterMemberCommandHandler : ICommandHandler<RegisterMemberCommand, Result<MemberId>>
    {
        private readonly ISession _session;
        private readonly ILogger _logger;
        private readonly IPictureStore _pictureStore;

        public RegisterMemberCommandHandler(ISession session, ILogger logger, IPictureStore pictureStore)
        {
            _session = session;
            _logger = logger.ForContext<RegisterMemberCommand>();
            _pictureStore = pictureStore;
        }

        public async ValueTask<Result<MemberId>> HandleAsync(RegisterMemberCommand command, CancellationToken cancellationToken)
        {
            var nicknameValidationResult = Nickname.Create(command.Nickname);
            var eMailValidationResult = Email.Create(command.Email);
            var passwordValidationResult = Password.Create(command.Password);
            var fullNameValidationResult = FullName.Create(command.Name, command.Surname);

            var validationResult = Result.Combine(nicknameValidationResult, eMailValidationResult, passwordValidationResult, fullNameValidationResult);
            if (validationResult.IsFailure)
            {
                _logger.Warning("Error during registration of member {Nickname}: Error message: {ErrorMessage}",
                    command.Nickname,
                    validationResult.Error.Description);
                return Result.Failure<MemberId>(validationResult.Error);
            }

            var usernameValidationResult = Username.Create(nicknameValidationResult.Value);
            if (usernameValidationResult.IsFailure)
            {
                _logger.Warning("Error during registration of member {Nickname}: Error message: {ErrorMessage}",
                    command.Nickname,
                    usernameValidationResult.Error.Description);
                return Result.Failure<MemberId>(usernameValidationResult.Error);
            }

            var availabilityResult = await CheckAvailabilityAsync(nicknameValidationResult.Value, usernameValidationResult.Value, eMailValidationResult.Value, cancellationToken);
            if (availabilityResult.IsFailure)
            {
                _logger.Warning("Error during registration of member {Nickname}: Error message: {ErrorMessage}",
                    command.Nickname,
                    availabilityResult.Error.Description);
                return Result.Failure<MemberId>(availabilityResult.Error);
            }

            var memberToRegister = Member.Register(
                nicknameValidationResult.Value,
                fullNameValidationResult.Value,
                command.Biography,
                usernameValidationResult.Value,
                passwordValidationResult.Value,
                eMailValidationResult.Value);

            if (command.ProfilePicture is { Length: > 0 })
            {
                var picture = JpegPicture.Normalize(command.ProfilePicture, PictureSizes.ProfilePicture);
                if (picture.IsFailure)
                {
                    return Result.Failure<MemberId>(MemberErrors.ProfilePictureUnsupported);
                }

                var profilePicture = await _pictureStore.SaveAsync(PictureContainers.Profiles, picture.Value, cancellationToken);
                memberToRegister.SetProfilePicture(profilePicture);
            }

            try
            {
                await _session.SaveAsync(memberToRegister, cancellationToken);
                await _session.FlushAsync(cancellationToken);
            }
            catch (ADOException ex)
            {
                _logger.Error("Error during registration of member {Nickname}. Error message: {ErrorMessage}",
                    command.Nickname,
                    ex.Message);

                return Result.Failure<MemberId>(DataErrors.SaveFailed(ex.Message));
            }

            _logger.Information("Member [{Nickname}({MemberID})] has just registered.",
                command.Nickname,
                memberToRegister.ID);

            return Result.Ok(memberToRegister.ID);
        }

        /// <remarks>
        /// The username is the nickname at registration, so a username already in use is reported as a taken nickname.
        /// </remarks>
        private async Task<Result> CheckAvailabilityAsync(Nickname nickname, Username username, Email email, CancellationToken cancellationToken)
        {
            var membersWithNickname = _session.QueryOver<Member>()
                .Where(Restrictions.Eq("Nickname", nickname.Value))
                .ToRowCountQuery()
                .FutureValue<int>();
            var accountsWithUsername = _session.QueryOver<Account>()
                .Where(Restrictions.Eq("Username", username.Value))
                .ToRowCountQuery()
                .FutureValue<int>();
            var accountsWithEmail = _session.QueryOver<Account>()
                .Where(Restrictions.Eq("Email", email.Value))
                .ToRowCountQuery()
                .FutureValue<int>();

            var nicknameInUse = await membersWithNickname.GetValueAsync(cancellationToken) > 0
                || await accountsWithUsername.GetValueAsync(cancellationToken) > 0;
            var emailInUse = await accountsWithEmail.GetValueAsync(cancellationToken) > 0;

            return Result.Combine(
                Result.FailureIf(nicknameInUse, MemberErrors.NicknameTaken),
                Result.FailureIf(emailInUse, AccountErrors.EmailInUse));
        }
    }
}
