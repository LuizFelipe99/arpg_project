using ArpgBase.Interface.Theming;
using Godot;

namespace ArpgBase.Interface;

public partial class PlayerFrameArt : Control
{
    private static readonly Color HealthColor = new("b8262b");
    private static readonly Color ManaColor = new("2c5cc4");
    private static readonly Color ExperienceColor = new("d6a63c");

    private readonly CryptStyleBox _barFrame = CryptStyles.CreateBarFrame();
    private readonly GlossStyleBox _healthFill = CryptStyles.CreateBarFill(HealthColor);
    private readonly GlossStyleBox _manaFill = CryptStyles.CreateBarFill(ManaColor);
    private readonly GlossStyleBox _experienceFill = CryptStyles.CreateBarFill(ExperienceColor);
    private readonly Texture2D _levelBadge = CryptStyles.Load("level_badge");
    private readonly Texture2D _paragonBadge = CryptStyles.Load("paragon_badge");

    private PlayerFrameLayout _layout = null!;
    private float _healthRatio;
    private float _manaRatio;
    private float _experienceRatio;
    private bool _showsParagon;

    public void Initialize(PlayerFrameLayout layout)
    {
        _layout = layout;
        MouseFilter = MouseFilterEnum.Ignore;
        TextureFilter = TextureFilterEnum.LinearWithMipmaps;
    }

    public void Display(float healthRatio, float manaRatio, float experienceRatio, bool showsParagon)
    {
        var changed = !Mathf.IsEqualApprox(_healthRatio, healthRatio)
            || !Mathf.IsEqualApprox(_manaRatio, manaRatio)
            || !Mathf.IsEqualApprox(_experienceRatio, experienceRatio)
            || _showsParagon != showsParagon;
        _healthRatio = healthRatio;
        _manaRatio = manaRatio;
        _experienceRatio = experienceRatio;
        _showsParagon = showsParagon;
        if (changed)
        {
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        DrawBar(_layout.HealthTop, _layout.HealthHeight, _healthRatio, _healthFill);
        DrawBar(_layout.ManaTop, _layout.ManaHeight, _manaRatio, _manaFill);
        DrawBar(_layout.ExperienceTop, _layout.ExperienceHeight, _experienceRatio, _experienceFill);
        DrawBadge(
            _levelBadge, _layout.LevelBadgeLeft, _layout.LevelBadgeTop, _layout.LevelBadgeWidth, _layout.LevelBadgeHeight);
        if (_showsParagon)
        {
            DrawBadge(
                _paragonBadge,
                _layout.ParagonBadgeLeft,
                _layout.ParagonBadgeTop,
                _layout.ParagonBadgeSize,
                _layout.ParagonBadgeSize);
        }
    }

    private void DrawBar(int top, int height, float ratio, GlossStyleBox fill)
    {
        if (height <= 0)
        {
            return;
        }

        var area = _layout.ToScreen(_layout.BarsLeft, top, _layout.BarWidth, height);
        var interior = CryptStyles.FindBarInterior(area);
        var fillWidth = interior.Size.X * Mathf.Clamp(ratio, 0f, 1f);
        DrawStyleBox(_barFrame, area);
        DrawStyleBox(fill, interior with { Size = new Vector2(fillWidth, interior.Size.Y) });
    }

    private void DrawBadge(Texture2D badge, int left, int top, int width, int height)
    {
        DrawTextureRect(badge, _layout.ToScreen(left, top, width, height), false);
    }
}
