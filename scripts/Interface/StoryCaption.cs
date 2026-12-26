using ArpgBase.Core;
using Godot;

namespace ArpgBase.Interface;

public partial class StoryCaption : Label
{
    private const double FadeSeconds = 0.5;
    private const double BaseSeconds = 2.2;
    private const double SecondsPerCharacter = 0.045;
    private const double MaximumSeconds = 7.5;
    private const int MaximumWaitingLines = 5;

    private static readonly Dictionary<StoryTone, Color> ToneColors = new()
    {
        [StoryTone.Narration] = new Color(0.9f, 0.87f, 0.8f),
        [StoryTone.Speech] = new Color(1f, 0.74f, 0.5f),
        [StoryTone.Quest] = new Color(0.98f, 0.85f, 0.45f)
    };

    private readonly Queue<(string Text, StoryTone Tone)> _waitingLines = [];
    private bool _isShowing;

    public StoryCaption()
    {
        AnchorLeft = AnchorRight = 0.5f;
        AnchorTop = AnchorBottom = 1f;
        OffsetLeft = -360f;
        OffsetRight = 360f;
        OffsetTop = -262f;
        OffsetBottom = -192f;
        HorizontalAlignment = HorizontalAlignment.Center;
        VerticalAlignment = VerticalAlignment.Bottom;
        AutowrapMode = TextServer.AutowrapMode.WordSmart;
        MouseFilter = MouseFilterEnum.Ignore;
        Modulate = Colors.Transparent;
        AddThemeFontSizeOverride("font_size", 18);
        AddThemeColorOverride("font_outline_color", Colors.Black);
        AddThemeConstantOverride("outline_size", 7);
    }

    public void Narrate(string text, StoryTone tone)
    {
        if (tone != StoryTone.Quest && !GameSettings.ShowsStory)
        {
            return;
        }

        if (_waitingLines.Count >= MaximumWaitingLines)
        {
            return;
        }

        _waitingLines.Enqueue((text, tone));
        if (!_isShowing)
        {
            ShowNext();
        }
    }

    private void ShowNext()
    {
        _isShowing = _waitingLines.TryDequeue(out var line);
        if (!_isShowing)
        {
            return;
        }

        Text = line.Text;
        var color = ToneColors[line.Tone];
        Modulate = new Color(color, 0f);
        var tween = CreateTween();
        tween.TweenProperty(this, "modulate:a", 1f, FadeSeconds);
        tween.TweenInterval(Math.Min(MaximumSeconds, BaseSeconds + line.Text.Length * SecondsPerCharacter));
        tween.TweenProperty(this, "modulate:a", 0f, FadeSeconds);
        tween.TweenCallback(Callable.From(ShowNext));
    }
}
