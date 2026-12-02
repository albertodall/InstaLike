using System.ComponentModel.DataAnnotations;
using System.Threading;
using System.Threading.Tasks;
using InstaLike.Core.Accounts;
using InstaLike.Core.SharedKernel;
using Mocha.Mediator;
using NHibernate;
using NHibernate.Criterion;
using Serilog;

namespace InstaLike.Web.Accounts
{
    public sealed class ChangeEmailModel
    {
        [Required(ErrorMessage = "E-Mail address not specified.")]
        [Display(Name = "E-Mail")]
        [DataType(DataType.EmailAddress, ErrorMessage = "E-Mail address not valid.")]
        public string Email { get; set; } = string.Empty;
    }

    public sealed class ChangeEmailCommand : ICommand<Result>
    {
        public AccountId AccountID { get; }
        public string Email { get; }

        public ChangeEmailCommand(AccountId accountID, string email)
        {
            AccountID = accountID;
            Email = email;
        }
    }

    internal sealed class ChangeEmailCommandHandler : ICommandHandler<ChangeEmailCommand, Result>
    {
        private readonly ISession _session;
        private readonly ILogger _logger;

        public ChangeEmailCommandHandler(ISession session, ILogger logger)
        {
            _session = session;
            _logger = logger.ForContext<ChangeEmailCommand>();
        }

        public async ValueTask<Result> HandleAsync(ChangeEmailCommand command, CancellationToken cancellationToken)
        {
            var email = Email.Create(command.Email);
            if (email.IsFailure)
            {
                return Result.Failure(email.Error);
            }

            var account = await _session.GetAsync<Account>(command.AccountID, cancellationToken);
            if (account is null)
            {
                return Result.Failure(AccountErrors.NotFound(command.AccountID));
            }

            var availability = await CheckEmailAvailabilityAsync(command.AccountID, email.Value, cancellationToken);
            if (availability.IsFailure)
            {
                return availability;
            }

            account.ChangeEmailAddress(email.Value);

            _logger.Information("Account [{Username}({AccountID})] changed its email address.", account.Username, command.AccountID);
            return Result.Ok();
        }

        private async Task<Result> CheckEmailAvailabilityAsync(AccountId accountID, Email email, CancellationToken cancellationToken)
        {
            var otherAccountsWithEmail = await _session.QueryOver<Account>()
                .Where(Restrictions.Eq("Email", email.Value))
                .And(a => a.ID != accountID)
                .RowCountAsync(cancellationToken);

            return Result.FailureIf(otherAccountsWithEmail > 0, AccountErrors.EmailInUse);
        }
    }
}
