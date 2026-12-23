using ArpgBase.Core;
using Godot;

namespace ArpgBase.World;

public partial class AmbientParticles : Node2D
{
    private const int DrawOrder = 3;
    private const float RestartDistance = 700f;
    private const float FadeInEnd = 0.2f;
    private const float FadeOutStart = 0.7f;

    private static readonly Vector2 EmissionExtents = new(1300f, 800f);
    private static readonly Color Invisible = new(1f, 1f, 1f, 0f);

    private readonly List<CpuParticles2D> _emitters = [];

    public void Initialize(AtmosphereDefinition atmosphere)
    {
        ZIndex = DrawOrder;
        PhysicsInterpolationMode = PhysicsInterpolationModeEnum.Off;
        foreach (var layer in atmosphere.Layers)
        {
            var emitter = CreateEmitter(layer);
            _emitters.Add(emitter);
            AddChild(emitter);
        }
    }

    public override void _EnterTree()
    {
        GameSettings.AmbientParticlesChanged += ShowIfWanted;
        ShowIfWanted();
    }

    public override void _ExitTree()
    {
        GameSettings.AmbientParticlesChanged -= ShowIfWanted;
    }

    public override void _Process(double delta)
    {
        if (GetViewport().GetCamera2D() is not { } camera)
        {
            return;
        }

        var viewCenter = camera.GetScreenCenterPosition();
        var hasJumped = GlobalPosition.DistanceTo(viewCenter) > RestartDistance;
        GlobalPosition = viewCenter;
        if (!hasJumped)
        {
            return;
        }

        foreach (var emitter in _emitters)
        {
            emitter.Restart();
        }
    }

    private void ShowIfWanted()
    {
        Visible = GameSettings.ShowsAmbientParticles;
        SetProcess(Visible);
        foreach (var emitter in _emitters)
        {
            emitter.Emitting = Visible;
        }
    }

    private static CpuParticles2D CreateEmitter(AtmosphereLayer layer)
    {
        var textureSize = layer.IsGlowing ? ShapeTextures.Glow.GetWidth() : 1f;
        var angle = Mathf.DegToRad(layer.DirectionDegrees);
        return new CpuParticles2D
        {
            Amount = layer.ParticleCount,
            Lifetime = layer.LifetimeSeconds,
            Preprocess = layer.LifetimeSeconds,
            LocalCoords = false,
            Texture = layer.IsGlowing ? ShapeTextures.Glow : null,
            TextureFilter = layer.IsGlowing ? TextureFilterEnum.LinearWithMipmaps : TextureFilterEnum.Nearest,
            Material = layer.IsGlowing ? CreateGlowMaterial() : null,
            EmissionShape = CpuParticles2D.EmissionShapeEnum.Rectangle,
            EmissionRectExtents = EmissionExtents,
            Gravity = Vector2.Zero,
            Direction = Vector2.FromAngle(angle),
            Spread = layer.SpreadDegrees,
            InitialVelocityMin = layer.MinimumSpeed,
            InitialVelocityMax = layer.MaximumSpeed,
            ScaleAmountMin = layer.MinimumSize / textureSize,
            ScaleAmountMax = layer.MaximumSize / textureSize,
            ColorInitialRamp = CreatePalette(layer.Colors),
            ColorRamp = CreateFade()
        };
    }

    private static CanvasItemMaterial CreateGlowMaterial()
    {
        return new CanvasItemMaterial
        {
            BlendMode = CanvasItemMaterial.BlendModeEnum.Add,
            LightMode = CanvasItemMaterial.LightModeEnum.Unshaded
        };
    }

    private static Gradient CreatePalette(IReadOnlyList<string> colors)
    {
        return new Gradient
        {
            InterpolationMode = Gradient.InterpolationModeEnum.Constant,
            Offsets = Enumerable.Range(0, colors.Count).Select(index => (float)index / colors.Count).ToArray(),
            Colors = colors.Select(color => Color.FromHtml(color)).ToArray()
        };
    }

    private static Gradient CreateFade()
    {
        return new Gradient
        {
            Offsets = [0f, FadeInEnd, FadeOutStart, 1f],
            Colors = [Invisible, Colors.White, Colors.White, Invisible]
        };
    }
}
