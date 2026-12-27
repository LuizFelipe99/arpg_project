using System.Runtime.CompilerServices;
using System.Text;

namespace ArpgBase.Core;

[InterpolatedStringHandler]
public ref struct LocalizedText
{
    private readonly StringBuilder? _template;
    private readonly List<object?>? _values;
    private DefaultInterpolatedStringHandler _originalText;

    public LocalizedText(int literalLength, int valueCount)
    {
        if (!Localization.IsTranslating)
        {
            _originalText = new DefaultInterpolatedStringHandler(literalLength, valueCount, Localization.DisplayCulture);
            return;
        }

        _template = new StringBuilder(literalLength);
        _values = new List<object?>(valueCount);
    }

    public void AppendLiteral(string literal)
    {
        if (_template is null)
        {
            _originalText.AppendLiteral(literal);
            return;
        }

        _template.Append(literal.Replace("{", "{{").Replace("}", "}}"));
    }

    public void AppendFormatted<TValue>(TValue value) => AppendFormatted(value, null);

    public void AppendFormatted<TValue>(TValue value, string? format)
    {
        if (_template is null)
        {
            _originalText.AppendFormatted(value, format);
            return;
        }

        _template.Append('{').Append(_values!.Count);
        if (format is not null)
        {
            _template.Append(':').Append(format);
        }

        _template.Append('}');
        _values.Add(value);
    }

    internal string ToText()
    {
        return _template is null
            ? _originalText.ToStringAndClear()
            : string.Format(Localization.DisplayCulture, Localization.ToEnglish(_template.ToString()), [.. _values!]);
    }
}
