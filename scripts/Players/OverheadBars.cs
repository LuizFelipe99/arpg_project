using ArpgBase.Core;
using Godot;

namespace ArpgBase.Players;

public partial class OverheadBars : Node2D
{
    private const float BarWidth = 52f;
    private const float HealthHeight = 6f;
    private const float ManaHeight = 3f;
    private const float BarGap = 1f;
    private const float Border = 1f;
    private const float HeightAboveFeet = 66f;

    private static readonly Color FrameColor = new(0.03f, 0.03f, 0.04f, 0.85f);
    private static readonly Color EmptyColor = new(0.22f, 0.07f, 0.07f, 0.9f);
    private static readonly Color HealthColor = new("d9413a");
    private static readonly Color ManaColor = new("4b8fe0");

    private PlayerVitals _vitals = null!;
    private Character _character = null!;

    public void Initialize(PlayerVitals vitals, Character character)
    {
        _vitals = vitals;
        _character = character;
        Position = Vector2.Up * HeightAboveFeet;
        ZIndex = 10;
        Material = new CanvasItemMaterial { LightMode = CanvasItemMaterial.LightModeEnum.Unshaded };
    }

    public override void _Process(double delta)
    {
        Visible = GameSettings.ShowsHealthBar && _vitals.IsAlive;
        if (Visible)
        {
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        var stats = _character.Stats;
        var showsMana = GameSettings.ShowsManaBar;
        var frameHeight = HealthHeight + (showsMana ? BarGap + ManaHeight : 0f) + Border * 2f;
        DrawRect(new Rect2(-BarWidth / 2f - Border, -Border, BarWidth + Border * 2f, frameHeight), FrameColor);
        DrawFill(0f, HealthHeight, _vitals.Health / stats.MaximumHealth, HealthColor);
        if (!showsMana)
        {
            return;
        }

        DrawFill(HealthHeight + BarGap, ManaHeight, _vitals.Mana / stats.MaximumMana, ManaColor);
    }

    private void DrawFill(float top, float height, float ratio, Color color)
    {
        DrawRect(new Rect2(-BarWidth / 2f, top, BarWidth, height), EmptyColor);
        DrawRect(new Rect2(-BarWidth / 2f, top, BarWidth * Mathf.Clamp(ratio, 0f, 1f), height), color);
    }
}
