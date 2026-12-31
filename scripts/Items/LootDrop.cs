using ArpgBase.Core;
using ArpgBase.Visuals;
using Godot;

namespace ArpgBase.Items;

public partial class LootDrop : Pickup
{
    private const float BeamHeight = 90f;
    private const float IconSize = 42f;
    private const float NameDistance = 20f;
    private const float HiddenIconOpacity = 0.55f;
    private const string RevealAction = "reveal_loot";

    private Color _rarityColor;
    private bool _hasBeam;
    private RarityDefinition _rarity = null!;
    private IReadOnlyList<MeasuredStat> _measuredStats = [];
    private bool _isAllowedByFilter = true;

    public event Action? Clicked;

    public ItemInstance Item { get; private set; } = null!;

    public int SharedId { get; set; }

    public bool IsRevealed { get; private set; } = true;

    protected override bool IsCollectedOnTouch => false;

    public void ExpireAfter(double seconds)
    {
        var timer = new Godot.Timer { WaitTime = seconds, OneShot = true, Autostart = true };
        timer.Timeout += QueueFree;
        AddChild(timer);
    }

    public void Initialize(ItemInstance item, GameCatalog catalog)
    {
        Item = item;
        var definition = catalog.GetItem(item.DefinitionId);
        var rarity = catalog.GetRarity(item.RarityId);
        _rarityColor = Color.FromHtml(rarity.ColorHex);
        _hasBeam = rarity.AffixCount > 1;
        ShowDetailedIcon(definition.IconPath, IconSize);

        var nameLabel = GetNode<Label>("NameLabel");
        nameLabel.Text = definition.Name;
        nameLabel.Modulate = _rarityColor;
        nameLabel.MouseFilter = Control.MouseFilterEnum.Stop;
        nameLabel.MouseDefaultCursorShape = Control.CursorShape.PointingHand;
        nameLabel.GuiInput += HandleNameInput;
        _rarity = rarity;
        _measuredStats = new ItemStatMeasurer(catalog).Measure(item);
    }

    public override void _EnterTree()
    {
        base._EnterTree();
        Emissive.Register(this);
        GameSettings.LootFilterChanged += ApplyLootFilter;
        ApplyLootFilter();
    }

    public override void _ExitTree()
    {
        base._ExitTree();
        GameSettings.LootFilterChanged -= ApplyLootFilter;
    }

    public override void _Process(double delta)
    {
        RefreshReveal();
    }

    public override void _Ready()
    {
        var nameLabel = GetNode<Label>("NameLabel");
        nameLabel.Size = nameLabel.GetMinimumSize();
        nameLabel.Position = new Vector2(-nameLabel.Size.X / 2f, NameDistance);
    }

    private void ApplyLootFilter()
    {
        _isAllowedByFilter = GameSettings.LootFilter.Allows(_rarity, _measuredStats);
        RefreshReveal();
    }

    private void RefreshReveal()
    {
        var isRevealed = _isAllowedByFilter || Input.IsActionPressed(RevealAction);
        if (IsRevealed == isRevealed)
        {
            return;
        }

        IsRevealed = isRevealed;
        GetNode<Label>("NameLabel").Visible = isRevealed;
        GetNode<Sprite2D>("Icon").Modulate = new Color(Colors.White, isRevealed ? 1f : HiddenIconOpacity);
        QueueRedraw();
    }

    private void HandleNameInput(InputEvent inputEvent)
    {
        if (!inputEvent.IsActionPressed("attack"))
        {
            return;
        }

        GetViewport().SetInputAsHandled();
        Clicked?.Invoke();
    }

    public override void _Draw()
    {
        if (!IsRevealed)
        {
            return;
        }

        DrawCircle(Vector2.Zero, 20f, new Color(_rarityColor, 0.16f));
        DrawArc(Vector2.Zero, 20f, 0f, Mathf.Tau, 24, new Color(_rarityColor, 0.7f), 2f);
        if (!_hasBeam)
        {
            return;
        }

        var baseColor = new Color(_rarityColor, 0.55f);
        var topColor = new Color(_rarityColor, 0f);
        DrawPolygon(
            [new Vector2(-9f, 0f), new Vector2(9f, 0f), new Vector2(4f, -BeamHeight), new Vector2(-4f, -BeamHeight)],
            [baseColor, baseColor, topColor, topColor]);
    }
}
