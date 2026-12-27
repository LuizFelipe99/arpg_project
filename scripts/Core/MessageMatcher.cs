using System.Text.RegularExpressions;

namespace ArpgBase.Core;

public sealed partial class MessageMatcher
{
    private const int ShortestTemplateText = 4;

    private readonly IReadOnlyDictionary<string, string> _translations;
    private readonly List<(Regex Pattern, string Translation)> _templates;

    public MessageMatcher(IReadOnlyDictionary<string, string> translations)
    {
        _translations = translations;
        _templates = translations
            .Where(entry => ValuePattern().IsMatch(entry.Key) && CountTextLength(entry.Key) >= ShortestTemplateText)
            .OrderByDescending(entry => CountTextLength(entry.Key))
            .Select(entry => (CreatePattern(entry.Key), entry.Value))
            .ToList();
    }

    public string Translate(string message)
    {
        if (_translations.TryGetValue(message, out var translation))
        {
            return translation;
        }

        foreach (var (pattern, template) in _templates)
        {
            var match = pattern.Match(message);
            if (match.Success)
            {
                return FillTemplate(template, match);
            }
        }

        return message;
    }

    private string FillTemplate(string template, Match match)
    {
        return ValuePattern().Replace(template, value =>
        {
            var capturedText = match.Groups[$"value{value.Groups[1].Value}"].Value;
            return _translations.GetValueOrDefault(capturedText, capturedText);
        });
    }

    private static Regex CreatePattern(string template)
    {
        var literals = ValuePattern().Split(template);
        var pattern = string.Concat(literals.Select((part, partIndex) =>
            partIndex % 2 == 0 ? Regex.Escape(part) : $"(?<value{part}>.+?)"));
        return new Regex($"^{pattern}$", RegexOptions.Singleline | RegexOptions.CultureInvariant);
    }

    private static int CountTextLength(string template) => ValuePattern().Replace(template, string.Empty).Length;

    [GeneratedRegex(@"\{(\d+)(?::[^}]*)?\}")]
    private static partial Regex ValuePattern();
}
