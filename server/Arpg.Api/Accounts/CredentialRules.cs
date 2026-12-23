using System.Text.RegularExpressions;

namespace Arpg.Api.Accounts;

public static partial class CredentialRules
{
    public const int MaximumNameLength = 20;

    private const int MinimumPasswordLength = 8;
    private const int MaximumPasswordLength = 128;

    public static AccountError? FindProblem(Credentials credentials)
    {
        if (credentials.Name is null || !NamePattern().IsMatch(credentials.Name))
        {
            return AccountError.InvalidName;
        }

        return credentials.Password?.Length is >= MinimumPasswordLength and <= MaximumPasswordLength
            ? null
            : AccountError.InvalidPassword;
    }

    public static string Normalize(string name) => name.ToLowerInvariant();

    [GeneratedRegex(@"\A[A-Za-z0-9_]{3,20}\z")]
    private static partial Regex NamePattern();
}
