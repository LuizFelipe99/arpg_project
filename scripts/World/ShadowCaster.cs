using Godot;

namespace ArpgBase.World;

public readonly record struct ShadowCaster(
    SpriteSilhouette Silhouette,
    Vector2 FootPosition,
    float Scale,
    bool IsMirrored)
{
    private const string BodyNodeName = "Body";

    public static IEnumerable<ShadowCaster> FindIn(Node2D standingProps)
    {
        foreach (var prop in standingProps.GetChildren().OfType<Node2D>())
        {
            if (FindBody(prop) is not { Texture: not null } body)
            {
                continue;
            }

            yield return FromSprite(body, body == prop ? Vector2.Zero : prop.Position);
        }
    }

    private static Sprite2D? FindBody(Node2D prop)
    {
        return prop as Sprite2D ?? prop.GetNodeOrNull<Sprite2D>(BodyNodeName);
    }

    private static ShadowCaster FromSprite(Sprite2D sprite, Vector2 parentPosition)
    {
        var area = sprite.GetRect();
        var foot = new Vector2(area.GetCenter().X, area.End.Y);
        return new ShadowCaster(
            SpriteSilhouette.Of(sprite.Texture, new Vector2I(sprite.Hframes, sprite.Vframes)),
            parentPosition + sprite.Position + foot * sprite.Scale,
            sprite.Scale.X,
            sprite.FlipH);
    }
}
