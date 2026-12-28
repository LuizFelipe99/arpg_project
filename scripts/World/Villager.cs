using ArpgBase.Core;
using ArpgBase.Mobile;
using ArpgBase.Quests;
using Godot;

namespace ArpgBase.World;

public partial class Villager : Interactable
{
    private const float ArtScale = 3f / ArtResolution.SpriteDensity;
    private const float TalkRadius = 74f;
    private const float BodyRadius = 14f;
    private const float FloorSquash = 0.45f;
    private const float BodyCenterOffset = 6f;
    private const float MarkHeight = 88f;
    private const uint InteractionLayer = 8;
    private const uint PlayerLayer = 2;

    private static readonly Vector2 SpeechSize = new(260f, 70f);
    private static readonly Color BodyTint = new(0.78f, 0.76f, 0.78f);
    private static readonly Color ShadowColor = new(0f, 0f, 0f, 0.35f);
    private static readonly Color MarkColor = new(1f, 0.82f, 0.32f);
    private static readonly Color MarkEdgeColor = new(0.16f, 0.1f, 0.08f);
    private static readonly Color SpeechColor = new(1f, 0.95f, 0.84f);

    private readonly Label _speechLabel = WorldLabel.Create(SpeechSize);

    private VillagerDefinition _definition = null!;
    private QuestLog _quests = null!;
    private QuestChapter _chapter = null!;

    public string PersonName => _definition.Name;

    public void Initialize(VillagerDefinition definition, QuestLog quests)
    {
        _definition = definition;
        _quests = quests;
        _chapter = quests.Chapters.First(chapter => chapter.Id == definition.ChapterId);
        CollisionLayer = InteractionLayer;
        CollisionMask = PlayerLayer;
        Monitorable = false;
        AddChild(new CollisionShape2D { Shape = new CircleShape2D { Radius = TalkRadius } });
        AddBody();
        var art = GD.Load<Texture2D>(definition.TexturePath);
        AddChild(new Sprite2D
        {
            Texture = art,
            Scale = Vector2.One * ArtScale,
            Modulate = BodyTint,
            Position = new Vector2(BodyCenterOffset, -art.GetHeight() * ArtScale / 2f)
        });
        AddLabels();
        PlayerApproached += _ => Speak();
        PlayerLeft += () => _speechLabel.Visible = false;
    }

    public override void _Draw()
    {
        DrawSetTransform(Vector2.Zero, 0f, new Vector2(1f, FloorSquash));
        DrawCircle(Vector2.Zero, 20f, ShadowColor);
        DrawSetTransform(Vector2.Zero);
        if (!_speechLabel.Visible && HasReward())
        {
            DrawRewardMark();
        }
    }

    private void Speak()
    {
        var isGrateful = FindOwnQuests().All(_quests.IsClaimed);
        _speechLabel.Text = isGrateful ? _definition.Farewell : _definition.Greeting;
        _speechLabel.Visible = true;
    }

    private IEnumerable<QuestDefinition> FindOwnQuests()
    {
        return _chapter.Quests.Where(quest => quest.Giver == _definition.Name);
    }

    private bool HasReward() => FindOwnQuests().Any(_quests.CanClaim);

    private void DrawRewardMark()
    {
        var bob = Mathf.Sin(ElapsedSeconds * 1.6f) * 2f;
        var top = new Vector2(0f, -MarkHeight - 16f + bob);
        DrawRect(new Rect2(top + new Vector2(-4f, -2f), new Vector2(8f, 22f)), MarkEdgeColor);
        DrawRect(new Rect2(top + new Vector2(-2f, 0f), new Vector2(4f, 11f)), MarkColor);
        DrawRect(new Rect2(top + new Vector2(-2f, 14f), new Vector2(4f, 4f)), MarkColor);
    }

    private void AddBody()
    {
        var body = new StaticBody2D();
        body.AddChild(new CollisionShape2D
        {
            Position = Vector2.Up * (BodyRadius / 2f),
            Shape = new CircleShape2D { Radius = BodyRadius }
        });
        AddChild(body);
    }

    private void AddLabels()
    {
        var promptLabel = WorldLabel.Create(SpeechSize);
        promptLabel.Name = "PromptLabel";
        promptLabel.Text = MobilePlatform.HideKeys($"[F] {_definition.Name}");
        promptLabel.Position = new Vector2(-SpeechSize.X / 2f, 12f);
        AddChild(promptLabel);
        _speechLabel.Position = new Vector2(-SpeechSize.X / 2f, -MarkHeight - SpeechSize.Y);
        _speechLabel.VerticalAlignment = VerticalAlignment.Bottom;
        _speechLabel.Modulate = SpeechColor;
        _speechLabel.Visible = false;
        AddChild(_speechLabel);
    }
}
