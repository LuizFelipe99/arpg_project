using ArpgBase.Core;
using Godot;

namespace ArpgBase.World;

public sealed class SceneryPainter(ZoneLayout layout, SceneryDefinition scenery, Random random)
{
    private readonly SceneryPlanter _planter = new(layout, scenery, random);

    public IReadOnlyList<Sprite2D> Paint(Node2D ground, Node2D standingProps, Rect2I area)
    {
        foreach (var detail in _planter.PlantDetails(area))
        {
            ground.AddChild(CreateSprite(detail));
        }

        var standingSprites = _planter.PlantStandingProps(area).Select(CreateSprite).ToList();
        foreach (var standingSprite in standingSprites)
        {
            standingProps.AddChild(standingSprite);
        }

        return standingSprites;
    }

    private Sprite2D CreateSprite(PlantedProp planted)
    {
        var texture = GD.Load<Texture2D>(planted.Prop.TexturePath);
        return new Sprite2D
        {
            Texture = texture,
            Position = planted.Position,
            Scale = Vector2.One * scenery.PropScale / ArtResolution.SpriteDensity,
            Centered = false,
            Offset = new Vector2(-(texture.GetWidth() / 2), -texture.GetHeight()),
            FlipH = planted.IsMirrored
        };
    }
}
