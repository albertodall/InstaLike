using System.Collections.Generic;
using System.Text.RegularExpressions;
using InstaLike.Core.SharedKernel;

namespace InstaLike.Core.Membership
{
    /// <summary>
    /// Represents a person's name and surname.
    /// </summary>
    /// <remarks>
    /// Equality is case-insensitive for both the name and surname.
    /// The string representation combines them with a space.
    /// </remarks>
    public sealed partial class FullName : ValueObject
    {
        private const int RegexTimeoutMilliseconds = 1000;

        public string Name { get; }
        public string Surname { get; }

#pragma warning disable CS8618
        private FullName() { }
#pragma warning restore CS8618

        private FullName(string name, string surname) : this()
        {
            Name = name;
            Surname = surname;
        }

        public static Result<FullName> Create(string name, string surname)
        {
            if (string.IsNullOrEmpty(name))
            {
                return Result.Failure<FullName>(MemberErrors.NameEmpty);
            }

            if (string.IsNullOrEmpty(surname))
            {
                return Result.Failure<FullName>(MemberErrors.SurnameEmpty);
            }

            return Result.Ok(new FullName(name, surname));
        }

        public static explicit operator FullName(string fullname)
        {
            fullname = Whitespace().Replace(fullname, " ");
            var splittedFullName = fullname.Split(' ', 2);
            return Create(splittedFullName[0], splittedFullName[1]).Value;
        }

        public static implicit operator string(FullName fullname)
        {
            return fullname.ToString();
        }

        public override string ToString()
        {
            return $"{Name} {Surname}";
        }

        protected override IEnumerable<object> GetEqualityComponents()
        {
            yield return Name.ToUpperInvariant();
            yield return Surname.ToUpperInvariant();
        }

        [GeneratedRegex(@"\s+", RegexOptions.None, RegexTimeoutMilliseconds)]
        private static partial Regex Whitespace();
    }
}
