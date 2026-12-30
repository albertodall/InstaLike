using FluentNHibernate.Mapping;
using InstaLike.Core.Accounts;
using InstaLike.Web.Data.Types;

namespace InstaLike.Web.Data.Mapping
{
    internal sealed class AccountMapping : ClassMap<Account>
    {
        public AccountMapping()
        {
            Table("[Account]");

            Id(p => p.ID).CustomType<TypedIdType<AccountId>>().GeneratedBy.Assigned();

            Component(p => p.Username, m =>
            {
                m.Map(p => p.Value).Column("Username").AnsiString(20).Not.Nullable();
            });

            Component(p => p.Password, m =>
            {
                m.Map(p => p.Value).Column("Password").AnsiString(64).Not.Nullable();
            });

            Component(p => p.Email, m =>
            {
                m.Map(p => p.Value).Column("Email").AnsiString(50).Not.Nullable();
            });

            Map(p => p.SecurityStamp)
                .Not.Nullable();
            Map(p => p.FailedLogInAttempts)
                .Not.Nullable();
            Map(p => p.LockedOutUntil);
        }
    }
}
