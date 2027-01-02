using ArpgBase.Core;
using Godot;

namespace ArpgBase.Visuals;

public partial class SceneGrade : Node
{
    private const string VignetteShaderPath = "res://assets/shaders/vignette.gdshader";
    private const int WorldLayer = 0;
    private const float MiddleTone = 0.5f;

    private readonly WorldEnvironment _worldEnvironment = new();
    private readonly CanvasLayer _vignette = new() { Layer = WorldLayer };

    private VisualRules _rules = null!;
    private Godot.Environment _environment = null!;

    public void Initialize(VisualRules rules)
    {
        _rules = rules;
        _environment = CreateEnvironment(rules);
        _vignette.AddChild(CreateVignette(rules));
        AddChild(_worldEnvironment);
        AddChild(_vignette);
        Apply();
    }

    public override void _EnterTree()
    {
        GameSettings.VisualsChanged += Apply;
    }

    public override void _ExitTree()
    {
        GameSettings.VisualsChanged -= Apply;
        GetViewport().UseHdr2D = false;
    }

    private void Apply()
    {
        GetViewport().UseHdr2D = VisualQuality.UsesHighDynamicRange;
        _worldEnvironment.Environment = VisualQuality.UsesHighDynamicRange ? _environment : null;
        _environment.GlowIntensity = GameSettings.ReducesFlashes ? _rules.CalmGlowIntensity : _rules.GlowIntensity;
        _vignette.Visible = VisualQuality.IsEnhanced;
        Emissive.Refresh(GetTree(), VisualQuality.FindEmission(_rules));
    }

    private static Godot.Environment CreateEnvironment(VisualRules rules)
    {
        return new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Canvas,
            BackgroundCanvasMaxLayer = WorldLayer,
            TonemapMode = Godot.Environment.ToneMapper.Reinhardt,
            TonemapExposure = rules.Exposure,
            TonemapWhite = rules.WhitePoint,
            GlowEnabled = true,
            GlowBlendMode = Godot.Environment.GlowBlendModeEnum.Additive,
            GlowStrength = rules.GlowStrength,
            GlowBloom = 0f,
            GlowHdrThreshold = rules.GlowThreshold,
            AdjustmentEnabled = true,
            AdjustmentContrast = rules.Contrast,
            AdjustmentSaturation = rules.Saturation,
            AdjustmentColorCorrection = CreateToneRamp(rules)
        };
    }

    private static GradientTexture1D CreateToneRamp(VisualRules rules)
    {
        var gradient = new Gradient
        {
            Offsets = [0f, MiddleTone, 1f],
            Colors =
            [
                Color.FromHtml(rules.ShadowColorHex),
                Color.FromHtml(rules.MiddleColorHex),
                Color.FromHtml(rules.HighlightColorHex)
            ]
        };
        return new GradientTexture1D { Gradient = gradient };
    }

    private static ColorRect CreateVignette(VisualRules rules)
    {
        var material = new ShaderMaterial { Shader = GD.Load<Shader>(VignetteShaderPath) };
        material.SetShaderParameter("opacity", rules.VignetteOpacity);
        var vignette = new ColorRect { Material = material, MouseFilter = Control.MouseFilterEnum.Ignore };
        vignette.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        return vignette;
    }
}
