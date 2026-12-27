using System.Text.RegularExpressions;

namespace ArpgBase.Accounts;

public static partial class CredentialRules
{
    public const int MinimumPasswordLength = 8;

    public static string? FindNameProblem(string name)
    {
        return NamePattern().IsMatch(name)
            ? null
            : Localize("O nome precisa ter de 3 a 20 letras sem acento, números ou _.");
    }

    public static string? FindPasswordProblem(string password)
    {
        return password.Length >= MinimumPasswordLength
            ? null
            : Localize($"A senha precisa ter pelo menos {MinimumPasswordLength} caracteres. A sua tem {password.Length}.");
    }

    [GeneratedRegex(@"\A[A-Za-z0-9_]{3,20}\z")]
    private static partial Regex NamePattern();
}
