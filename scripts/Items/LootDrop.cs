using ArpgBase.Core;
using Godot;

namespace ArpgBase.Items;

public partial class LootDrop : Pickup
{
    private const float BeamHeight = 90f;
    private const float IconSize = 42f;
    private const float NameDistance = 20f;

    private Color _rarityColor;
    private bool _hasBeam;

    public event Action? Clicked;

    public ItemInstance Item { get; private set; } = null!;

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
    }

    public override void _Ready()
    {
        var nameLabel = GetNode<Label>("NameLabel");
        nameLabel.Size = nameLabel.GetMinimumSize();
        nameLabel.Position = new Vector2(-nameLabel.Size.X / 2f, NameDistance);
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
