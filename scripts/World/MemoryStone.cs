using ArpgBase.Quests;
using Godot;

namespace ArpgBase.World;

public partial class MemoryStone : Interactable
{
    private const float PixelSize = 3f;
    private const float ReadRadius = 70f;
    private const float GlowSpeed = 1.2f;
    private const float ReadGlow = 0.35f;
    private const uint InteractionLayer = 8;
    private const uint PlayerLayer = 2;

    private static readonly Vector2 PromptSize = new(240f, 24f);
    private static readonly Color ShadowColor = new(0f, 0f, 0f, 0.35f);
    private static readonly Color GlyphColor = new(1f, 0.78f, 0.42f);

    private static readonly Dictionary<char, Color> StoneColors = new()
    {
        ['O'] = new Color("1e1c26"),
        ['L'] = new Color("8d8a9a"),
        ['M'] = new Color("6a6778"),
        ['D'] = new Color("4a4756")
    };

    private static readonly string[] Art =
    [
        "...OOOOO...",
        "..OLLMMMO..",
        ".OLLMMMMDO.",
        ".OLMMGMMDO.",
        ".OLMGGGMDO.",
        ".OLMMGMMDO.",
        ".OLMMGMMDO.",
        ".OLMGMGMDO.",
        ".OLMGMGMDO.",
        ".OLMMMMMDO.",
        ".OLMMGMMDO.",
        "OLMMMMMMDDO",
        "OMMMMMMDDDO",
        "OOOOOOOOOOO"
    ];

    public MemoryDefinition Memory { get; private set; } = null!;
    public bool IsRead { get; private set; }

    public void Initialize(MemoryDefinition memory, bool isRead)
    {
        Memory = memory;
        CollisionLayer = InteractionLayer;
        CollisionMask = PlayerLayer;
        Monitorable = false;
        AddChild(new CollisionShape2D { Shape = new CircleShape2D { Radius = ReadRadius } });
        var promptLabel = WorldLabel.Create(PromptSize);
        promptLabel.Name = "PromptLabel";
        promptLabel.Position = new Vector2(-PromptSize.X / 2f, 10f);
        AddChild(promptLabel);
        SetPrompt(Localize("[F] Pedra da memória"));
        if (isRead)
        {
            MarkRead();
        }
    }

    public void MarkRead()
    {
        IsRead = true;
        SetPrompt(Localize($"{Memory.Title} (no Diário)"));
    }

    public override void _Draw()
    {
        DrawSetTransform(Vector2.Zero, 0f, new Vector2(1f, 0.4f));
        DrawCircle(Vector2.Zero, 22f, ShadowColor);
        DrawSetTransform(Vector2.Zero);
        var corner = new Vector2(-Art[0].Length / 2f, -Art.Length) * PixelSize;
        for (var row = 0; row < Art.Length; row++)
        {
            for (var column = 0; column < Art[row].Length; column++)
            {
                DrawPixel(Art[row][column], corner + new Vector2(column, row) * PixelSize);
            }
        }
    }

    private void DrawPixel(char code, Vector2 position)
    {
        var area = new Rect2(position, Vector2.One * PixelSize);
        if (code == 'G')
        {
            DrawRect(area, StoneColors['D'].Lerp(GlyphColor, FindGlow()));
            return;
        }

        if (StoneColors.TryGetValue(code, out var color))
        {
            DrawRect(area, color);
        }
    }

    private float FindGlow()
    {
        return IsRead ? ReadGlow : 0.8f + 0.2f * Mathf.Sin(ElapsedSeconds * GlowSpeed);
    }
}
