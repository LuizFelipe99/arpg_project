using ArpgBase.Core;
using Godot;

namespace ArpgBase.World;

public sealed class SceneryPainter(ZoneLayout layout, SceneryDefinition scenery, Random random)
{
    private readonly SceneryPlanter _planter = new(layout, scenery, random);

    public SceneryCuller Paint(Node2D ground, Node2D standingProps, Rect2I area)
    {
        foreach (var detail in _planter.PlantDetails(area))
        {
            ground.AddChild(CreateSprite(detail));
        }

        var sceneryCuller = new SceneryCuller();
        sceneryCuller.Initialize(_planter.PlantStandingProps(area), standingProps, CreateSprite);
        return sceneryCuller;
    }

    private Sprite2D CreateSprite(PlantedProp planted)
    {
        var texture = TextureCache.Load(planted.Prop.TexturePath);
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
