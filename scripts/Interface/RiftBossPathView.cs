using ArpgBase.Core;
using ArpgBase.Players;
using ArpgBase.Rifts;
using ArpgBase.Interface.Theming;
using Godot;

namespace ArpgBase.Interface;

public partial class RiftBossPathView : Control
{
    private const int MinimumSlotCount = 4;
    private const float SideMargin = 44f;
    private const float MarkerRadius = 26f;
    private const float RouteDotSpacing = 13f;
    private const int RouteSampleCount = 40;
    private const float MaximumSlotSpacing = 96f;
    private const float HighRow = 58f;
    private const float LowRow = 128f;
    private const int LabelFontSize = 13;

    private static readonly Vector2 ViewSize = new(400f, 200f);
    private static readonly Color BackgroundColor = new(0.09f, 0.05f, 0.12f);
    private static readonly Color BackgroundGlow = new(0.45f, 0.12f, 0.3f, 0.18f);
    private static readonly Color OutlineColor = new(0.08f, 0.06f, 0.1f);
    private static readonly Color LockedColor = new(0.3f, 0.29f, 0.36f);
    private static readonly Color DefeatedColor = new(0.95f, 0.72f, 0.24f);
    private static readonly Color RevealedRouteColor = new(1f, 0.86f, 0.5f);
    private static readonly Color HiddenRouteColor = new(0.6f, 0.58f, 0.66f, 0.5f);
    private static readonly Color LockedSpriteTint = new(0.08f, 0.07f, 0.1f);
    private static readonly Color HiddenLabelColor = new(0.68f, 0.66f, 0.74f);
    private static readonly Color TormentSealColor = new(0.95f, 0.35f, 0.55f);

    private readonly Dictionary<string, Texture2D> _textures = [];

    private Character _character = null!;
    private GameCatalog _catalog = null!;
    private Color _riftColor;
    private float _elapsedSeconds;
    private int _upcomingLevelStep;

    public event Action<RiftBossDefinition>? BossSelected;

    public RiftBossDefinition? SelectedBoss { get; private set; }

    private IReadOnlyList<RiftBossDefinition> Bosses { get; set; } = [];
    private int SlotCount => Math.Max(Bosses.Count, MinimumSlotCount);
    private float SlotSpacing => Mathf.Min(MaximumSlotSpacing, (Size.X - SideMargin * 2f) / (SlotCount - 1));

    public void Initialize(Character character, GameCatalog catalog)
    {
        _character = character;
        _catalog = catalog;
        Bosses = [.. catalog.RiftBosses, catalog.Torment.FinalBoss];
        _riftColor = Color.FromHtml(catalog.Rifts.ColorHex);
        _upcomingLevelStep = catalog.RiftBosses.Count > 0 ? catalog.RiftBosses[0].UnlockRiftLevel : 5;
        CustomMinimumSize = ViewSize;
        ClipContents = true;
        MouseFilter = MouseFilterEnum.Stop;
        foreach (var boss in Bosses)
        {
            _textures[boss.Id] = GD.Load<Texture2D>(catalog.GetEnemy(boss.EnemyId).TexturePath);
        }

        SelectedBoss = Bosses.LastOrDefault(_character.World.HasUnlocked) ?? Bosses.FirstOrDefault();
    }

    public void Select(RiftBossDefinition boss)
    {
        SelectedBoss = boss;
        QueueRedraw();
        BossSelected?.Invoke(boss);
    }

    public override void _Process(double delta)
    {
        if (!IsVisibleInTree())
        {
            return;
        }

        _elapsedSeconds += (float)delta;
        QueueRedraw();
    }

    public override void _GuiInput(InputEvent inputEvent)
    {
        if (inputEvent is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } click)
        {
            return;
        }

        var clickedIndex = Enumerable.Range(0, Bosses.Count)
            .FirstOrDefault(index => click.Position.DistanceTo(GetSlotPosition(index)) <= MarkerRadius + 6f, -1);
        if (clickedIndex < 0)
        {
            return;
        }

        Select(Bosses[clickedIndex]);
        AcceptEvent();
    }

    public override void _Draw()
    {
        DrawBackground();
        for (var slotIndex = 1; slotIndex < SlotCount; slotIndex++)
        {
            DrawRoute(slotIndex - 1, slotIndex);
        }

        for (var bossIndex = 0; bossIndex < Bosses.Count; bossIndex++)
        {
            DrawBoss(bossIndex);
        }

        for (var slotIndex = Bosses.Count; slotIndex < SlotCount; slotIndex++)
        {
            DrawUpcoming(slotIndex);
        }
    }

    private Vector2 GetSlotPosition(int slotIndex)
    {
        var firstSlotX = (Size.X - SlotSpacing * (SlotCount - 1)) / 2f;
        return new Vector2(firstSlotX + slotIndex * SlotSpacing, slotIndex % 2 == 0 ? LowRow : HighRow);
    }

    private int GetSlotLevel(int slotIndex)
    {
        return slotIndex < Bosses.Count
            ? Bosses[slotIndex].UnlockRiftLevel
            : (Bosses.Count > 0 ? Bosses[^1].UnlockRiftLevel : 0) + _upcomingLevelStep * (slotIndex - Bosses.Count + 1);
    }

    private void DrawBackground()
    {
        var area = new Rect2(Vector2.Zero, Size);
        DrawRect(area, BackgroundColor);
        DrawCircle(area.GetCenter(), Size.X * 0.42f, BackgroundGlow);
        DrawRect(area, new Color(_riftColor, 0.6f), false, 2f);
    }

    private void DrawRoute(int fromSlot, int toSlot)
    {
        var start = GetSlotPosition(fromSlot);
        var end = GetSlotPosition(toSlot);
        var isRevealed = toSlot < Bosses.Count && _character.World.HasUnlocked(Bosses[toSlot]);
        var color = isRevealed ? RevealedRouteColor : HiddenRouteColor;
        var lastDot = start;
        for (var sampleIndex = 1; sampleIndex < RouteSampleCount; sampleIndex++)
        {
            var point = start.Lerp(end, (float)sampleIndex / RouteSampleCount);
            var isUnderMarker = Mathf.Min(point.DistanceTo(start), point.DistanceTo(end)) < MarkerRadius + 8f;
            if (isUnderMarker || point.DistanceTo(lastDot) < RouteDotSpacing)
            {
                continue;
            }

            lastDot = point;
            DrawCircle(point, 5f, new Color(OutlineColor, color.A));
            DrawCircle(point, 3f, color);
        }
    }

    private void DrawBoss(int bossIndex)
    {
        var boss = Bosses[bossIndex];
        var position = GetSlotPosition(bossIndex);
        var world = _character.World;
        var isUnlocked = world.HasUnlocked(boss);
        var color = world.HasDefeated(boss) ? DefeatedColor : isUnlocked ? Color.FromHtml(boss.ColorHex) : LockedColor;
        if (boss == SelectedBoss)
        {
            var pulse = 0.5f + 0.5f * Mathf.Sin(_elapsedSeconds * 3f);
            DrawArc(position, MarkerRadius + 7f + pulse * 3f, 0f, Mathf.Tau, 48, new Color(_riftColor, 0.95f - pulse * 0.45f), 3f);
        }

        DrawMarkerBase(position, color);
        var texture = _textures[boss.Id];
        var spriteSize = Vector2.One * MarkerRadius * 1.7f;
        DrawTextureRect(texture, new Rect2(position - spriteSize / 2f, spriteSize), false, isUnlocked ? Colors.White : LockedSpriteTint);
        if (world.HasDefeated(boss))
        {
            DrawCenteredText("✔", position + new Vector2(MarkerRadius - 2f, -MarkerRadius + 10f), 16, DefeatedColor);
        }

        var name = isUnlocked ? _catalog.GetEnemy(boss.EnemyId).Name.Split(',')[0] : Localize("Bloqueado");
        DrawCenteredText(name, position + Vector2.Down * (MarkerRadius + 17f), LabelFontSize, isUnlocked ? Colors.White : HiddenLabelColor);
        var subtitle = boss.IsFinal ? Localize($"Selos {world.TormentSealCount}/{_catalog.RiftBosses.Count}") : Localize($"Nível {boss.UnlockRiftLevel}");
        DrawCenteredText(subtitle, position + Vector2.Down * (MarkerRadius + 32f), LabelFontSize - 2, HiddenLabelColor);
        if (world.HasTormentSeal(boss))
        {
            DrawCircle(position + new Vector2(-MarkerRadius + 4f, -MarkerRadius + 6f), 6f, OutlineColor);
            DrawCircle(position + new Vector2(-MarkerRadius + 4f, -MarkerRadius + 6f), 4.5f, TormentSealColor);
        }
    }

    private void DrawUpcoming(int slotIndex)
    {
        var position = GetSlotPosition(slotIndex);
        DrawMarkerBase(position, LockedColor);
        DrawCenteredText("?", position + Vector2.Down * 7f, 20, HiddenLabelColor);
        DrawCenteredText(Localize("Em breve"), position + Vector2.Down * (MarkerRadius + 17f), LabelFontSize, HiddenLabelColor);
        DrawCenteredText(Localize($"Nível {GetSlotLevel(slotIndex)}"), position + Vector2.Down * (MarkerRadius + 32f), LabelFontSize - 2, HiddenLabelColor);
    }

    private void DrawMarkerBase(Vector2 position, Color color)
    {
        DrawCircle(position, MarkerRadius + 4f, OutlineColor);
        DrawCircle(position, MarkerRadius + 2f, color.Lightened(0.3f));
        DrawCircle(position, MarkerRadius - 1f, color.Darkened(0.55f));
    }

    private void DrawCenteredText(string text, Vector2 position, int fontSize, Color color)
    {
        var font = InterfaceFonts.Text;
        var textWidth = font.GetStringSize(text, fontSize: fontSize).X;
        var origin = position + Vector2.Left * textWidth / 2f;
        DrawStringOutline(font, origin, text, fontSize: fontSize, size: 6, modulate: OutlineColor);
        DrawString(font, origin, text, fontSize: fontSize, modulate: color);
    }
}
