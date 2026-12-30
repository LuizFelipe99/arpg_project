using ArpgBase.Core;
using ArpgBase.Interface.Theming;
using Godot;

namespace ArpgBase.Interface;

public partial class StoryCaption : MarginContainer
{
    private const double EntranceDelaySeconds = 0.35;
    private const double EntranceSeconds = 0.9;
    private const double ExitSeconds = 1.1;
    private const double QuickExitSeconds = 0.4;
    private const double BaseSeconds = 3.5;
    private const double SecondsPerCharacter = 0.06;
    private const double MaximumSeconds = 11.0;
    private const int MaximumWaitingLines = 5;
    private const int HeadingFontSize = 15;
    private const int TextFontSize = 21;
    private const float BandWidth = 860f;
    private const float RestingOffset = -148f;
    private const float RiseDistance = 26f;
    private const float ExitRiseDistance = 12f;
    private const float FadedEdgeRatio = 0.22f;
    private const float LineWidth = 2f;
    private const float DiamondRadius = 6f;

    private static readonly Color BandColor = InterfacePalette.Night with { A = 0.8f };
    private static readonly Color TextColor = InterfacePalette.Frost;

    private static readonly Dictionary<StoryTone, Color> AccentColors = new()
    {
        [StoryTone.Narration] = InterfacePalette.Portal,
        [StoryTone.Place] = new Color(0.55f, 0.78f, 0.85f),
        [StoryTone.Speech] = new Color(1f, 0.6f, 0.36f),
        [StoryTone.Quest] = new Color(1f, 0.85f, 0.4f)
    };

    private readonly Label _headingLabel = CreateLabel(HeadingFontSize);
    private readonly Label _textLabel = CreateLabel(TextFontSize);

    private Queue<StoryLine> _waitingLines = [];
    private Tween? _tween;
    private Color _accentColor;
    private StoryTone _shownTone;
    private bool _isShowing;

    public StoryCaption()
    {
        AnchorLeft = AnchorRight = 0.5f;
        AnchorTop = AnchorBottom = 1f;
        OffsetLeft = -BandWidth / 2f;
        OffsetRight = BandWidth / 2f;
        GrowVertical = GrowDirection.Begin;
        MouseFilter = MouseFilterEnum.Ignore;
        Modulate = Colors.Transparent;
        AddThemeConstantOverride("margin_left", 110);
        AddThemeConstantOverride("margin_right", 110);
        AddThemeConstantOverride("margin_top", 14);
        AddThemeConstantOverride("margin_bottom", 14);
        AddChild(CreateContent());
        PlaceAt(RestingOffset);
    }

    public void Narrate(StoryLine line)
    {
        if (line.Tone != StoryTone.Quest && !GameSettings.ShowsStory)
        {
            return;
        }

        if (line.Tone is StoryTone.Place or StoryTone.Speech)
        {
            ForgetPreviousPlaces();
        }

        if (_waitingLines.Count >= MaximumWaitingLines)
        {
            return;
        }

        _waitingLines.Enqueue(line);
        if (!_isShowing)
        {
            ShowNext();
        }
    }

    public override void _Draw()
    {
        var clearBand = new Color(BandColor, 0f);
        var clearAccent = new Color(_accentColor, 0f);
        DrawFadingStrip(0f, Size.Y, BandColor, clearBand);
        DrawFadingStrip(0f, LineWidth, _accentColor, clearAccent);
        DrawFadingStrip(Size.Y - LineWidth, LineWidth, _accentColor, clearAccent);
        DrawDiamond(new Vector2(Size.X / 2f, LineWidth / 2f));
        DrawDiamond(new Vector2(Size.X / 2f, Size.Y - LineWidth / 2f));
    }

    private static Label CreateLabel(int fontSize)
    {
        var label = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            MouseFilter = MouseFilterEnum.Ignore
        };
        label.AddThemeFontSizeOverride("font_size", fontSize);
        label.AddThemeColorOverride("font_outline_color", Colors.Black);
        label.AddThemeConstantOverride("outline_size", 5);
        return label;
    }

    private VBoxContainer CreateContent()
    {
        var content = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        content.AddThemeConstantOverride("separation", 2);
        _textLabel.AddThemeColorOverride("font_color", TextColor);
        content.AddChild(_headingLabel);
        content.AddChild(_textLabel);
        return content;
    }

    private void DrawFadingStrip(float top, float height, Color color, Color clearColor)
    {
        var fadeWidth = Size.X * FadedEdgeRatio;
        DrawStripPart(0f, fadeWidth, top, height, clearColor, color);
        DrawStripPart(fadeWidth, Size.X - fadeWidth, top, height, color, color);
        DrawStripPart(Size.X - fadeWidth, Size.X, top, height, color, clearColor);
    }

    private void DrawStripPart(float left, float right, float top, float height, Color leftColor, Color rightColor)
    {
        DrawPolygon(
            [new(left, top), new(right, top), new(right, top + height), new(left, top + height)],
            [leftColor, rightColor, rightColor, leftColor]);
    }

    private void DrawDiamond(Vector2 center)
    {
        DrawColoredPolygon(
            [
                center + Vector2.Up * DiamondRadius,
                center + Vector2.Right * DiamondRadius,
                center + Vector2.Down * DiamondRadius,
                center + Vector2.Left * DiamondRadius
            ],
            _accentColor);
    }

    private void ForgetPreviousPlaces()
    {
        _waitingLines = new Queue<StoryLine>(_waitingLines.Where(line => line.Tone != StoryTone.Place));
        if (!_isShowing || _shownTone != StoryTone.Place)
        {
            return;
        }

        _tween?.Kill();
        _tween = CreateTween();
        FadeOut(_tween, QuickExitSeconds);
    }

    private void ShowNext()
    {
        _isShowing = _waitingLines.TryDequeue(out var line);
        if (!_isShowing)
        {
            return;
        }

        Display(line!);
        _tween = CreateTween();
        _tween.TweenInterval(EntranceDelaySeconds);
        _tween.TweenProperty(this, "modulate:a", 1f, EntranceSeconds)
            .SetTrans(Tween.TransitionType.Sine)
            .SetEase(Tween.EaseType.Out);
        _tween.Parallel()
            .TweenMethod(Callable.From<float>(PlaceAt), RestingOffset + RiseDistance, RestingOffset, EntranceSeconds)
            .SetTrans(Tween.TransitionType.Cubic)
            .SetEase(Tween.EaseType.Out);
        _tween.TweenInterval(CalculateReadingSeconds(line!));
        FadeOut(_tween, ExitSeconds);
    }

    private void Display(StoryLine line)
    {
        _shownTone = line.Tone;
        _accentColor = AccentColors[line.Tone];
        _headingLabel.Visible = line.Heading.Length > 0;
        _headingLabel.Text = line.Heading.ToUpperInvariant();
        _headingLabel.AddThemeColorOverride("font_color", _accentColor);
        _textLabel.Text = line.Text;
        Modulate = new Color(Colors.White, 0f);
        PlaceAt(RestingOffset + RiseDistance);
        QueueRedraw();
    }

    private static double CalculateReadingSeconds(StoryLine line)
    {
        return Math.Min(MaximumSeconds, BaseSeconds + line.Text.Length * SecondsPerCharacter);
    }

    private void FadeOut(Tween tween, double seconds)
    {
        tween.TweenProperty(this, "modulate:a", 0f, seconds);
        tween.Parallel()
            .TweenProperty(this, "offset_top", -ExitRiseDistance, seconds)
            .AsRelative();
        tween.Parallel()
            .TweenProperty(this, "offset_bottom", -ExitRiseDistance, seconds)
            .AsRelative();
        tween.TweenCallback(Callable.From(ShowNext));
    }

    private void PlaceAt(float offset)
    {
        OffsetTop = offset;
        OffsetBottom = offset;
    }
}
