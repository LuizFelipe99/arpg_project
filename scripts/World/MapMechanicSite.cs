using Godot;

namespace ArpgBase.World;

public partial class MapMechanicSite : Interactable
{
    private const uint InteractableLayer = 8;
    private const uint PlayerLayer = 2;
    private const float RangeRadius = 80f;
    private const float PromptWidth = 320f;
    private const float PromptTop = 42f;

    public Color MarkerColor { get; private set; } = Colors.White;
    public bool IsMarked { get; protected set; } = true;
    public virtual string? RarityId => null;

    public event Action<MapMechanicSite>? Completed;

    protected void ReportCompletion()
    {
        Completed?.Invoke(this);
    }

    protected void BuildSite(Color markerColor, string prompt)
    {
        MarkerColor = markerColor;
        CollisionLayer = InteractableLayer;
        CollisionMask = PlayerLayer;
        Monitorable = false;
        AddChild(new CollisionShape2D { Shape = new CircleShape2D { Radius = RangeRadius } });
        AddChild(CreatePromptLabel(prompt));
    }

    protected void PaintPrompt(Color color)
    {
        GetNode<Label>("PromptLabel").AddThemeColorOverride("font_color", color);
    }

    private static Label CreatePromptLabel(string prompt)
    {
        var label = new Label
        {
            Name = "PromptLabel",
            Text = prompt,
            ZIndex = 5,
            Position = new Vector2(-PromptWidth / 2f, PromptTop),
            Size = new Vector2(PromptWidth, 24f),
            HorizontalAlignment = HorizontalAlignment.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        label.AddThemeColorOverride("font_outline_color", Colors.Black);
        label.AddThemeConstantOverride("outline_size", 6);
        label.AddThemeFontSizeOverride("font_size", 15);
        return label;
    }
}
