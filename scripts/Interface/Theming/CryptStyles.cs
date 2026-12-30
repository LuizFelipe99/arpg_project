using Godot;

namespace ArpgBase.Interface.Theming;

public static class CryptStyles
{
    private const float ButtonCorner = 26f;
    private const float CardCorner = 32f;
    private const float CardFrameWidth = 4f;
    private const float BarCorner = 18f;
    private const float BarFrameWidth = 3f;

    public static CryptStyleBox CreateCard(Color accent, float margin)
    {
        var card = new CryptStyleBox
        {
            Frame = Load("card"),
            Body = Load("panel"),
            Glow = Load("card_glow"),
            GlowColor = accent,
            Corner = Vector2.One * CardCorner,
            BodyInset = CardFrameWidth
        };
        card.SetContentMarginAll(margin);
        return card;
    }

    public static CryptStyleBox CreateFrame()
    {
        return new CryptStyleBox { Frame = Load("card"), Corner = Vector2.One * CardCorner };
    }

    public static CryptStyleBox CreateActiveButton(float horizontalMargin, float verticalMargin)
    {
        return new CryptStyleBox
        {
            Frame = Load("button_active"),
            Corner = Vector2.One * ButtonCorner,
            ContentMarginLeft = horizontalMargin,
            ContentMarginRight = horizontalMargin,
            ContentMarginTop = verticalMargin,
            ContentMarginBottom = verticalMargin
        };
    }

    public static CryptStyleBox CreateBarFrame()
    {
        return new CryptStyleBox { Frame = Load("bar"), Corner = Vector2.One * BarCorner };
    }

    public static GlossStyleBox CreateBarFill(Color color) => new() { Color = color };

    public static Rect2 FindBarInterior(Rect2 area)
    {
        return area.Grow(-Mathf.Min(BarFrameWidth, area.Size.Y * 0.27f));
    }

    public static Texture2D Load(string name) => GD.Load<Texture2D>($"res://assets/ui/crypt/{name}.png");
}
