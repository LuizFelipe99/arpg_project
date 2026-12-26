using ArpgBase.Core;
using ArpgBase.Players;
using ArpgBase.Quests;
using Godot;

namespace ArpgBase.Interface;

public partial class QuestTrackerView : VBoxContainer
{
    private const int TitleFontSize = 13;
    private const int LineFontSize = 12;

    private static readonly Color TitleColor = new(0.98f, 0.85f, 0.45f);
    private static readonly Color PendingColor = new(0.9f, 0.88f, 0.94f);
    private static readonly Color RewardColor = new(0.55f, 0.85f, 0.5f);

    private readonly Label _titleLabel = CreateLabel(TitleFontSize, TitleColor);
    private readonly Label _goalLabel = CreateLabel(LineFontSize, PendingColor);
    private readonly Label _rewardLabel = CreateLabel(LineFontSize, RewardColor);

    private QuestLog _quests = null!;
    private GameCatalog _catalog = null!;

    public void Initialize(Character character, GameCatalog catalog)
    {
        _quests = character.Quests;
        _catalog = catalog;
        MouseFilter = MouseFilterEnum.Ignore;
        AddThemeConstantOverride("separation", 1);
        AddChild(_titleLabel);
        AddChild(_goalLabel);
        AddChild(_rewardLabel);
        _quests.Changed += Refresh;
        Refresh();
    }

    private void Refresh()
    {
        var quest = _quests.CurrentChapter.Quests.FirstOrDefault(candidate => !_quests.IsComplete(candidate));
        _titleLabel.Visible = _goalLabel.Visible = quest is not null;
        if (quest is not null)
        {
            _titleLabel.Text = $"{quest.Title} (Diário [J])";
            _goalLabel.Text =
                $"{QuestTexts.DescribeGoal(quest, _catalog)}  {_quests.GetProgress(quest)}/{quest.Amount}";
        }

        var claimableCount = _quests.ClaimableCount;
        _rewardLabel.Visible = claimableCount > 0;
        _rewardLabel.Text = claimableCount == 1
            ? "1 recompensa espera no Diário [J]"
            : $"{claimableCount} recompensas esperam no Diário [J]";
    }

    private static Label CreateLabel(int fontSize, Color color)
    {
        var label = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Right,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            MouseFilter = MouseFilterEnum.Ignore,
            Modulate = color
        };
        label.AddThemeFontSizeOverride("font_size", fontSize);
        label.AddThemeColorOverride("font_outline_color", Colors.Black);
        label.AddThemeConstantOverride("outline_size", 5);
        return label;
    }
}
