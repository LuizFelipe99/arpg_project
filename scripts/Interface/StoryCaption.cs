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
        [StoryTone.Place] = new Color(0.9f, 0.87f, 0.8f),
        [StoryTone.Speech] = new Color(1f, 0.74f, 0.5f),
        [StoryTone.Quest] = new Color(0.98f, 0.85f, 0.45f)
    };

    private Queue<(string Text, StoryTone Tone)> _waitingLines = [];
    private Tween? _tween;
    private StoryTone _shownTone;
    private bool _isShowing;

    public StoryCaption()
    {
        AnchorLeft = AnchorRight = 0.5f;
        AnchorTop = AnchorBottom = 1f;
        OffsetLeft = -430f;
        OffsetRight = 430f;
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

        if (tone == StoryTone.Place)
        {
            ForgetPreviousPlaces();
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

    private void ForgetPreviousPlaces()
    {
        _waitingLines = new Queue<(string Text, StoryTone Tone)>(
            _waitingLines.Where(line => line.Tone != StoryTone.Place));
        if (!_isShowing || _shownTone != StoryTone.Place)
        {
            return;
        }

        _tween?.Kill();
        _tween = CreateTween();
        FadeOut(_tween);
    }

    private void ShowNext()
    {
        _isShowing = _waitingLines.TryDequeue(out var line);
        if (!_isShowing)
        {
            return;
        }

        Text = line.Text;
        _shownTone = line.Tone;
        var color = ToneColors[line.Tone];
        Modulate = new Color(color, 0f);
        _tween = CreateTween();
        _tween.TweenProperty(this, "modulate:a", 1f, FadeSeconds);
        _tween.TweenInterval(Math.Min(MaximumSeconds, BaseSeconds + line.Text.Length * SecondsPerCharacter));
        FadeOut(_tween);
    }

    private void FadeOut(Tween tween)
    {
        tween.TweenProperty(this, "modulate:a", 0f, FadeSeconds);
        tween.TweenCallback(Callable.From(ShowNext));
    }
}
