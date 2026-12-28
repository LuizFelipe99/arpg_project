using Godot;

namespace ArpgBase.Interface;

public sealed record PlayerFrameLayout(
    int PixelScale,
    float MarginLeft,
    float MarginTop,
    int PortraitSize,
    int PortraitInset,
    int BarSpacing,
    int BarWidth,
    int NameHeight,
    int HealthHeight,
    int ManaHeight,
    int ExperienceHeight,
    int BarGap,
    int LevelBadgeWidth,
    int LevelBadgeHeight,
    int LevelBadgeOverlap,
    int ParagonBadgeSize,
    int ParagonBadgeGap,
    int NameFontSize,
    int ValueFontSize,
    int LevelFontSize,
    int ParagonFontSize,
    bool ShowsParagon)
{
    public int BarsLeft => PortraitSize + BarSpacing;
    public int HealthTop => NameHeight;
    public int ManaTop => HealthTop + HealthHeight + BarGap;
    public int ExperienceTop => ManaTop + ManaHeight + BarGap;
    public int LevelBadgeLeft => (PortraitSize - LevelBadgeWidth) / 2;
    public int LevelBadgeTop => PortraitSize - LevelBadgeOverlap;
    public int ParagonBadgeLeft => LevelBadgeLeft + LevelBadgeWidth + ParagonBadgeGap;
    public int ParagonBadgeTop => LevelBadgeTop + (LevelBadgeHeight - ParagonBadgeSize) / 2;

    public Vector2 MinionCounterPosition => new Vector2(
        ParagonBadgeLeft + ParagonBadgeSize + ParagonBadgeGap,
        ExperienceTop + ExperienceHeight + ParagonBadgeGap) * PixelScale;

    public Rect2 ToScreen(int left, int top, int width, int height)
    {
        return new Rect2(left * PixelScale, top * PixelScale, width * PixelScale, height * PixelScale);
    }

    public Vector2 ToScreen(Vector2 gridPoint) => gridPoint * PixelScale;

    public Vector2 Size => new Vector2(
        BarsLeft + BarWidth + 4,
        Mathf.Max(LevelBadgeTop + LevelBadgeHeight, ExperienceTop + ExperienceHeight) + 1) * PixelScale;
}
