using ArpgBase.Core;
using Godot;

namespace ArpgBase.World;

public partial class WeatherLayer : Node2D
{
    private const float SwaySpeed = 0.55f;
    private const float GlimmerSpeed = 0.9f;
    private const float MaximumTilt = 0.5f;
    private const float MinimumSpeedFactor = 0.7f;
    private const int LayerIndex = 4;

    private static readonly Vector2 ReferenceView = new(1280f, 720f);
    private static readonly Vector2 CoveredArea = new(2400f, 1400f);

    private readonly List<Mote> _motes = [];
    private IReadOnlyList<WeatherDefinition> _weathers = [];
    private WeatherDefinition? _weather;
    private float _elapsedSeconds;

    public void Initialize(IReadOnlyList<WeatherDefinition> weathers)
    {
        _weathers = weathers;
        ZIndex = LayerIndex;
        Material = new CanvasItemMaterial { LightMode = CanvasItemMaterial.LightModeEnum.Unshaded };
    }

    public void Enter(ZoneDefinition zone)
    {
        _weather = _weathers.FirstOrDefault(weather => weather.ZoneIds.Contains(zone.Id));
        _motes.Clear();
        if (_weather is not null)
        {
            ScatterMotes(_weather);
        }

        QueueRedraw();
    }

    public override void _Process(double delta)
    {
        var isShown = _weather is not null && GameSettings.ShowsWeather;
        if (isShown != Visible)
        {
            Visible = isShown;
        }

        if (!isShown)
        {
            return;
        }

        _elapsedSeconds += (float)delta;
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_weather is null || GetViewport().GetCamera2D() is not { } camera)
        {
            return;
        }

        var center = camera.GetScreenCenterPosition();
        var visibleArea = new Rect2(center - CoveredArea / 2f, CoveredArea)
            .Intersection(new Rect2(center - GetViewportRect().Size / camera.Zoom / 2f, GetViewportRect().Size / camera.Zoom))
            .Grow(_weather.Width);
        foreach (var mote in _motes)
        {
            DrawMote(mote, _weather, center, visibleArea);
        }
    }

    private void DrawMote(Mote mote, WeatherDefinition weather, Vector2 center, Rect2 visibleArea)
    {
        var sway = Mathf.Sin(_elapsedSeconds * SwaySpeed + mote.Phase);
        var drift = new Vector2(weather.DriftX, weather.DriftY) * mote.SpeedFactor * _elapsedSeconds;
        var travelled = mote.Origin + drift + Vector2.Right * (sway * weather.Sway);
        var corner = center - CoveredArea / 2f;
        var position = corner + (travelled - corner).PosMod(CoveredArea);
        if (!visibleArea.HasPoint(position))
        {
            return;
        }

        var glow = 0.5f + 0.5f * Mathf.Sin(_elapsedSeconds * GlimmerSpeed + mote.Phase * 2f);
        var opacity = weather.Opacity * (1f - weather.Glimmer * glow);
        var size = new Vector2(weather.Width, weather.Height);
        DrawSetTransform(position, weather.Width > weather.Height ? sway * MaximumTilt : 0f);
        DrawRect(new Rect2(-size / 2f, size), new Color(mote.Color, opacity));
    }

    private void ScatterMotes(WeatherDefinition weather)
    {
        var areaRatio = CoveredArea.X * CoveredArea.Y / (ReferenceView.X * ReferenceView.Y);
        var count = Mathf.RoundToInt(weather.Count * areaRatio);
        for (var index = 0; index < count; index++)
        {
            _motes.Add(new Mote(
                new Vector2(GD.Randf(), GD.Randf()) * CoveredArea,
                GD.Randf() * Mathf.Tau,
                Mathf.Lerp(MinimumSpeedFactor, 1f, GD.Randf()),
                Color.FromHtml(weather.Colors[index % weather.Colors.Count])));
        }
    }

    private readonly record struct Mote(Vector2 Origin, float Phase, float SpeedFactor, Color Color);
}
