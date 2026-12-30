using ArpgBase.Players;
using Godot;

namespace ArpgBase.Interface;

public partial class BuildBar : HBoxContainer
{
    private static string OutsideTownStatus => Localize("Troque de build na cidade.");

    private static readonly Color ActiveColor = new(1.4f, 1.4f, 1.4f);
    private static readonly Color PointsColor = new(1f, 0.85f, 0.4f);
    private static readonly Color InactiveColor = new(1f, 1f, 1f, 0.6f);

    private readonly List<Button> _buildButtons = [];
    private readonly LineEdit _nameEdit = new()
    {
        CustomMinimumSize = new Vector2(110f, 0f),
        MaxLength = Character.MaximumBuildNameLength,
        TooltipText = Localize("Nome da build ativa (Enter para salvar)")
    };

    private readonly MenuButton _copyButton = new() { Text = Localize("Copiar para"), FocusMode = FocusModeEnum.None };
    private readonly Label _statusLabel = new();
    private readonly Label _pointsLabel = new()
    {
        HorizontalAlignment = HorizontalAlignment.Right,
        SizeFlagsHorizontal = SizeFlags.ExpandFill,
        MouseFilter = MouseFilterEnum.Pass
    };

    private Character _character = null!;
    private Func<bool> _isInTown = () => true;

    public void Initialize(Character character, Func<bool> isInTown)
    {
        _character = character;
        _isInTown = isInTown;
        AddThemeConstantOverride("separation", 4);
        for (var buildIndex = 0; buildIndex < Character.BuildCount; buildIndex++)
        {
            AddChild(CreateBuildButton(buildIndex));
        }

        _nameEdit.AddThemeFontSizeOverride("font_size", 12);
        _nameEdit.TextSubmitted += RenameActiveBuild;
        _copyButton.AddThemeFontSizeOverride("font_size", 12);
        _copyButton.GetPopup().IdPressed += targetIndex => _character.CopyActiveBuild((int)targetIndex);
        _statusLabel.AddThemeFontSizeOverride("font_size", 11);
        _statusLabel.AddThemeColorOverride("font_color", new Color(1f, 0.6f, 0.5f));
        AddChild(_nameEdit);
        AddChild(_copyButton);
        AddChild(_statusLabel);
        _pointsLabel.AddThemeColorOverride("font_color", PointsColor);
        _pointsLabel.AddThemeFontSizeOverride("font_size", 14);
        AddChild(_pointsLabel);
    }

    public void Refresh()
    {
        var buildNames = _character.BuildNames;
        for (var buildIndex = 0; buildIndex < _buildButtons.Count; buildIndex++)
        {
            var isActive = buildIndex == _character.ActiveBuildIndex;
            _buildButtons[buildIndex].Text = $"{buildIndex + 1}";
            _buildButtons[buildIndex].TooltipText = isActive ? Localize($"{buildNames[buildIndex]} (ativa)") : buildNames[buildIndex];
            _buildButtons[buildIndex].Modulate = isActive ? ActiveColor : InactiveColor;
        }

        if (!_nameEdit.HasFocus())
        {
            _nameEdit.Text = buildNames[_character.ActiveBuildIndex];
        }

        RefreshCopyMenu(buildNames);
        RefreshPoints();
    }

    private void RefreshPoints()
    {
        var skills = _character.Skills;
        _pointsLabel.Text = Localize($"Magia: {skills.AvailableSkillPoints} de {skills.EarnedSkillPoints}"
            + $"   •   Aprimoramento: {skills.AvailableAugmentPoints} de {skills.EarnedAugmentPoints}");
        _pointsLabel.TooltipText = _character.IsAtMaximumLevel
            ? Localize($"Total máximo: depois do nível {Character.MaximumLevel}, só Paragon.")
            : string.Empty;
    }

    private Button CreateBuildButton(int buildIndex)
    {
        var buildButton = new Button { FocusMode = FocusModeEnum.None, CustomMinimumSize = new Vector2(30f, 26f) };
        buildButton.Pressed += () => SwitchBuild(buildIndex);
        _buildButtons.Add(buildButton);
        return buildButton;
    }

    private void SwitchBuild(int buildIndex)
    {
        if (buildIndex == _character.ActiveBuildIndex)
        {
            return;
        }

        if (!_isInTown())
        {
            _statusLabel.Text = OutsideTownStatus;
            return;
        }

        _statusLabel.Text = string.Empty;
        _character.SwitchBuild(buildIndex);
    }

    private void RenameActiveBuild(string name)
    {
        _character.RenameActiveBuild(name);
        _nameEdit.ReleaseFocus();
    }

    private void RefreshCopyMenu(IReadOnlyList<string> buildNames)
    {
        var copyMenu = _copyButton.GetPopup();
        copyMenu.Clear();
        for (var buildIndex = 0; buildIndex < buildNames.Count; buildIndex++)
        {
            if (buildIndex == _character.ActiveBuildIndex)
            {
                continue;
            }

            copyMenu.AddItem($"{buildIndex + 1}: {buildNames[buildIndex]}", buildIndex);
        }
    }
}
