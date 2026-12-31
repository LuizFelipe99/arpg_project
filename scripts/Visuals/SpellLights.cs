using ArpgBase.Core;
using Godot;

namespace ArpgBase.Visuals;

public partial class SpellLights : Node2D
{
    private const int TextureSize = 256;
    private const float RiseSeconds = 0.05f;
    private const float RadiusReach = 1.9f;
    private const float MinimumReach = 110f;
    private const float MaximumReach = 420f;
    private const float FaintLight = 0.01f;

    private readonly List<Flare> _flares = [];

    private VisualRules _rules = null!;
    private Texture2D _texture = null!;

    public void Initialize(VisualRules rules)
    {
        _rules = rules;
        _texture = CreateFalloff();
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
    }

    public void Shine(Vector2 position, float radius, Color color, float seconds)
    {
        if (_flares.Count >= VisualQuality.FindSpellLightLimit(_rules))
        {
            return;
        }

        var reach = Mathf.Clamp(radius * RadiusReach, MinimumReach, MaximumReach);
        var light = new PointLight2D
        {
            Position = position,
            Texture = _texture,
            TextureScale = reach * 2f / TextureSize,
            Color = color,
            Energy = 0f
        };
        AddChild(light);
        _flares.Add(new Flare(light, seconds));
    }

    public void Clear()
    {
        _flares.ForEach(flare => flare.Light.QueueFree());
        _flares.Clear();
    }

    public override void _Process(double delta)
    {
        var energy = VisualQuality.FindSpellLightEnergy(_rules) * GameSettings.SpellBrightness;
        for (var index = _flares.Count - 1; index >= 0; index--)
        {
            var flare = _flares[index];
            flare.ElapsedSeconds += (float)delta;
            if (flare.ElapsedSeconds >= flare.Seconds)
            {
                flare.Light.QueueFree();
                _flares.RemoveAt(index);
                continue;
            }

            flare.Light.Energy = Mathf.Max(FaintLight, energy * FindStrength(flare));
        }
    }

    private static float FindStrength(Flare flare)
    {
        var rise = Mathf.Min(1f, flare.ElapsedSeconds / RiseSeconds);
        var fade = 1f - flare.ElapsedSeconds / flare.Seconds;
        return rise * fade * fade;
    }

    private static GradientTexture2D CreateFalloff()
    {
        var gradient = new Gradient
        {
            Offsets = [0f, 0.25f, 0.55f, 1f],
            Colors = [Colors.White, new Color(0.62f, 0.62f, 0.62f), new Color(0.18f, 0.18f, 0.18f), Colors.Black]
        };
        return new GradientTexture2D
        {
            Gradient = gradient,
            Width = TextureSize,
            Height = TextureSize,
            Fill = GradientTexture2D.FillEnum.Radial,
            FillFrom = new Vector2(0.5f, 0.5f),
            FillTo = new Vector2(1f, 0.5f)
        };
    }

    private sealed class Flare(PointLight2D light, float seconds)
    {
        public PointLight2D Light { get; } = light;
        public float Seconds { get; } = seconds;
        public float ElapsedSeconds { get; set; }
    }
}
