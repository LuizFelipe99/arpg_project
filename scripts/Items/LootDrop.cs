using ArpgBase.Core;
using Godot;

namespace ArpgBase.Items;

public partial class LootDrop : Pickup
{
    private const float BeamHeight = 90f;
    private const float IconSize = 42f;

    private Color _rarityColor;
    private bool _hasBeam;

    public void Initialize(ItemInstance item, GameCatalog catalog)
    {
        var definition = catalog.GetItem(item.DefinitionId);
        var rarity = catalog.GetRarity(item.RarityId);
        _rarityColor = Color.FromHtml(rarity.ColorHex);
        _hasBeam = rarity.AffixCount > 1;
        ShowDetailedIcon(definition.IconPath, IconSize);

        var nameLabel = GetNode<Label>("NameLabel");
        nameLabel.Text = definition.Name;
        nameLabel.Modulate = _rarityColor;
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
