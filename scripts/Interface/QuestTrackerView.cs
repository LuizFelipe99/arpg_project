using ArpgBase.Core;
using ArpgBase.Players;
using ArpgBase.Quests;
using ArpgBase.World;
using Godot;

namespace ArpgBase.Interface;

public partial class QuestTrackerView : PanelContainer
{
    private const int CaptionFontSize = 12;
    private const int TitleFontSize = 18;
    private const int AdviceFontSize = 14;
    private const int DetailFontSize = 13;
    private const int MaximumOtherQuests = 3;
    private const float ProgressBarHeight = 8f;
    private const float TextWidth = 275f;

    private static readonly Color BackgroundColor = new(0.05f, 0.04f, 0.08f, 0.78f);
    private static readonly Color AccentColor = new(0.98f, 0.8f, 0.35f);
    private static readonly Color CaptionColor = new(0.72f, 0.69f, 0.8f);
    private static readonly Color AdviceColor = new(0.95f, 0.93f, 0.98f);
    private static readonly Color DoneColor = new(0.55f, 0.88f, 0.5f);
    private static readonly Color TrackColor = new(0.2f, 0.18f, 0.26f, 0.9f);

    private readonly Label _captionLabel = CreateLabel(CaptionFontSize, CaptionColor);
    private readonly Label _titleLabel = CreateLabel(TitleFontSize, AccentColor);
    private readonly Label _goalLabel = CreateLabel(DetailFontSize, CaptionColor);
    private readonly ProgressBar _progressBar = CreateProgressBar();
    private readonly Label _adviceLabel = CreateLabel(AdviceFontSize, AdviceColor);
    private readonly Label _othersLabel = CreateLabel(DetailFontSize, CaptionColor);
    private readonly Label _rewardLabel = CreateLabel(DetailFontSize, DoneColor);

    private QuestLog _quests = null!;
    private GameCatalog _catalog = null!;
    private ZoneDefinition? _zone;

    public QuestAdvice? Advice { get; private set; }
    public QuestDefinition? CurrentQuest => _quests.CurrentQuest;

    public void Initialize(Character character, GameCatalog catalog)
    {
        _quests = character.Quests;
        _catalog = catalog;
        MouseFilter = MouseFilterEnum.Ignore;
        AddThemeStyleboxOverride("panel", CreateBackground());
        var content = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        content.AddThemeConstantOverride("separation", 4);
        foreach (var child in new Control[]
            { _captionLabel, _titleLabel, _goalLabel, _progressBar, _adviceLabel, _othersLabel, _rewardLabel })
        {
            content.AddChild(child);
        }

        AddChild(content);
        MinimumSizeChanged += FitToContent;
        character.World.Changed += Refresh;
        _quests.Changed += Refresh;
        Refresh();
    }

    public void ShowZone(ZoneDefinition zone)
    {
        _zone = _catalog.FindZone(zone.Id);
        Refresh();
    }

    private void FitToContent() => CallDeferred(Control.MethodName.ResetSize);

    private void Refresh()
    {
        var quest = _quests.CurrentQuest;
        Advice = quest is null ? null : _quests.Guide.Advise(quest, _zone);
        SelfModulate = quest is null ? Colors.Transparent : Colors.White;
        foreach (var label in new[] { _captionLabel, _titleLabel, _goalLabel, _adviceLabel })
        {
            label.Visible = quest is not null;
        }

        _progressBar.Visible = quest is { Amount: > 1 };
        if (quest is not null)
        {
            DisplayQuest(quest);
        }

        DisplayOthers(quest);
        FitToContent();
    }

    private void DisplayQuest(QuestDefinition quest)
    {
        var isComplete = _quests.IsComplete(quest);
        _captionLabel.Text = $"MISSÃO ATUAL  •  {_quests.FindChapter(quest).Name}  •  Diário [J]";
        _titleLabel.Text = quest.Title;
        _goalLabel.Text = _quests.Guide.DescribeGoal(quest);
        _progressBar.MaxValue = quest.Amount;
        _progressBar.Value = _quests.GetProgress(quest);
        _adviceLabel.Text = $"{(isComplete ? "✓" : "»")} {Advice!.Text}";
        _adviceLabel.Modulate = isComplete ? DoneColor : AdviceColor;
    }

    private void DisplayOthers(QuestDefinition? currentQuest)
    {
        var others = _quests.ListActive().Where(quest => quest != currentQuest).ToList();
        var pendingQuests = others.Where(quest => !_quests.IsComplete(quest)).Take(MaximumOtherQuests).ToList();
        _othersLabel.Visible = pendingQuests.Count > 0;
        _othersLabel.Text = "Outras ativas:\n" + string.Join('\n', pendingQuests.Select(DescribeOther));
        var claimableCount = others.Count(_quests.CanClaim);
        _rewardLabel.Visible = claimableCount > 0;
        _rewardLabel.Text = claimableCount == 1
            ? "✓ 1 recompensa para receber [J]"
            : $"✓ {claimableCount} recompensas para receber [J]";
    }

    private string DescribeOther(QuestDefinition quest)
    {
        return quest.Amount > 1
            ? $"•  {quest.Title}  {_quests.GetProgress(quest):N0}/{quest.Amount:N0}"
            : $"•  {quest.Title}";
    }

    private static StyleBoxFlat CreateBackground()
    {
        return new StyleBoxFlat
        {
            BgColor = BackgroundColor,
            BorderColor = AccentColor,
            BorderWidthLeft = 3,
            CornerRadiusTopLeft = 4,
            CornerRadiusBottomLeft = 4,
            CornerRadiusTopRight = 4,
            CornerRadiusBottomRight = 4,
            ContentMarginLeft = 12f,
            ContentMarginTop = 8f,
            ContentMarginRight = 10f,
            ContentMarginBottom = 9f
        };
    }

    private static ProgressBar CreateProgressBar()
    {
        var progressBar = new ProgressBar
        {
            ShowPercentage = false,
            CustomMinimumSize = new Vector2(0f, ProgressBarHeight),
            MouseFilter = MouseFilterEnum.Ignore
        };
        progressBar.AddThemeStyleboxOverride("background", CreateBarStyle(TrackColor));
        progressBar.AddThemeStyleboxOverride("fill", CreateBarStyle(AccentColor));
        progressBar.AddThemeFontSizeOverride("font_size", 1);
        return progressBar;
    }

    private static StyleBoxFlat CreateBarStyle(Color color)
    {
        return new StyleBoxFlat
        {
            BgColor = color,
            CornerRadiusTopLeft = 3,
            CornerRadiusTopRight = 3,
            CornerRadiusBottomLeft = 3,
            CornerRadiusBottomRight = 3
        };
    }

    private static Label CreateLabel(int fontSize, Color color)
    {
        var label = new Label
        {
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize = new Vector2(TextWidth, 0f),
            MouseFilter = MouseFilterEnum.Ignore,
            Modulate = color
        };
        label.AddThemeFontSizeOverride("font_size", fontSize);
        label.AddThemeColorOverride("font_outline_color", Colors.Black);
        label.AddThemeConstantOverride("outline_size", 4);
        return label;
    }
}
