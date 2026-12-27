using ArpgBase.Accounts;
using ArpgBase.Actions;
using ArpgBase.Core;
using ArpgBase.Persistence;
using ArpgBase.Players;
using Godot;

namespace ArpgBase.Interface;

public partial class CharacterSelection : Control
{
    private const int MaximumCharacterCount = 12;
    private const int VersionLabelMargin = 12;
    private const float ClassPortraitSize = 130f;

    private static readonly Vector2 ClassButtonSize = new(170f, 196f);
    private static readonly Vector2 FamilyButtonSize = new(150f, 36f);

    private readonly ICharacterRepository _repository = GameSession.Saves.Characters;
    private readonly Dictionary<CharacterClass, Button> _classButtons = [];
    private readonly Dictionary<ClassFamily, Button> _familyButtons = [];
    private readonly HBoxContainer _specializationRow = new();

    [Export] private VBoxContainer _characterList = null!;
    [Export] private HBoxContainer _classRow = null!;
    [Export] private Label _classDescriptionLabel = null!;
    [Export] private LineEdit _nameField = null!;
    [Export] private Button _createButton = null!;
    [Export] private Label _statusLabel = null!;

    private GameCatalog _catalog = null!;
    private CharacterClass _selectedClass = null!;

    public override void _Ready()
    {
        GameSettings.Apply();
        _catalog = new GameCatalog();
        BuildFamilyPicker();
        SelectFamily(_catalog.ClassFamilies[0]);
        _nameField.TextSubmitted += _ => CreateCharacter();
        _createButton.Pressed += CreateCharacter;
        ShowCharacters();
        AddChild(CreateVersionLabel());
        AddChild(CreateAccountRow());
        AddChild(LanguagePicker.CreateForScreen(GetTree(), GameSession.CharacterSelectionScenePath));
    }

    private HBoxContainer CreateAccountRow()
    {
        var accountLabel = new Label
        {
            Text = GameSession.IsOnline ? Localize($"Conta: {GameSession.AccountName}") : Localize("Modo offline")
        };
        var switchButton = new Button { Text = GameSession.IsOnline ? Localize("Trocar de conta") : Localize("Voltar ao login") };
        switchButton.Pressed += () => SwitchAccount(switchButton);
        var accountRow = new HBoxContainer();
        accountRow.AddThemeConstantOverride("separation", 12);
        accountRow.AddChild(accountLabel);
        accountRow.AddChild(switchButton);
        accountRow.SetAnchorsAndOffsetsPreset(LayoutPreset.TopLeft, LayoutPresetMode.Minsize, VersionLabelMargin);
        return accountRow;
    }

    private async void SwitchAccount(Button switchButton)
    {
        switchButton.Disabled = true;
        await GameSession.SwitchAccountAsync(GetTree());
        if (!IsInsideTree())
        {
            return;
        }

        switchButton.Disabled = false;
        if (GameSession.IsOnline)
        {
            _statusLabel.Text = Localize("Espere a conexão voltar para trocar de conta.");
        }
    }

    private static Label CreateVersionLabel()
    {
        var versionLabel = new Label { Text = GameVersion.Describe(), Modulate = new Color(1f, 1f, 1f, 0.6f) };
        versionLabel.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomLeft, LayoutPresetMode.Minsize, VersionLabelMargin);
        return versionLabel;
    }

    private void BuildFamilyPicker()
    {
        var familyRow = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        familyRow.AddThemeConstantOverride("separation", 8);
        foreach (var family in _catalog.ClassFamilies)
        {
            var familyButton = new Button { Text = family.Name, ToggleMode = true, CustomMinimumSize = FamilyButtonSize };
            familyButton.AddThemeFontSizeOverride("font_size", 16);
            familyButton.Pressed += () => SelectFamily(family);
            _familyButtons[family] = familyButton;
            familyRow.AddChild(familyButton);
        }

        _specializationRow.Alignment = BoxContainer.AlignmentMode.Center;
        _specializationRow.AddThemeConstantOverride("separation", 8);
        var pickerColumn = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        pickerColumn.AddThemeConstantOverride("separation", 10);
        pickerColumn.AddChild(familyRow);
        pickerColumn.AddChild(_specializationRow);
        _classRow.AddChild(pickerColumn);
    }

    private void SelectFamily(ClassFamily family)
    {
        foreach (var (candidate, familyButton) in _familyButtons)
        {
            familyButton.SetPressedNoSignal(candidate == family);
        }

        foreach (var oldButton in _specializationRow.GetChildren())
        {
            oldButton.QueueFree();
        }

        _classButtons.Clear();
        var specializations = _catalog.Classes.Where(candidate => candidate.FamilyId == family.Id).ToList();
        foreach (var characterClass in specializations)
        {
            _specializationRow.AddChild(CreateClassButton(characterClass));
        }

        SelectClass(specializations[0]);
    }

    private Button CreateClassButton(CharacterClass characterClass)
    {
        var portrait = new CharacterPortrait();
        portrait.Display(_catalog.GetSkinOrDefault(null, characterClass), ClassPortraitSize);
        var nameLabel = new Label
        {
            Text = characterClass.Name,
            HorizontalAlignment = HorizontalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            MouseFilter = MouseFilterEnum.Ignore
        };
        nameLabel.AddThemeFontSizeOverride("font_size", 15);
        var content = new VBoxContainer
        {
            Alignment = BoxContainer.AlignmentMode.Center,
            MouseFilter = MouseFilterEnum.Ignore
        };
        content.AddChild(portrait);
        content.AddChild(nameLabel);

        var classButton = new Button { ToggleMode = true, CustomMinimumSize = ClassButtonSize };
        classButton.AddChild(content);
        content.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        classButton.Pressed += () => SelectClass(characterClass);
        _classButtons[characterClass] = classButton;
        return classButton;
    }

    private string DescribeClass(CharacterClass characterClass)
    {
        var style = _catalog.GetCombatStyle(characterClass);
        return $"{characterClass.Description}\n{style.Name}: {style.Description}";
    }

    private void SelectClass(CharacterClass characterClass)
    {
        _selectedClass = characterClass;
        _classDescriptionLabel.Text = DescribeClass(characterClass);
        foreach (var (candidate, classButton) in _classButtons)
        {
            classButton.SetPressedNoSignal(candidate == characterClass);
            classButton.Modulate = candidate == characterClass ? Colors.White : new Color(0.55f, 0.55f, 0.6f);
        }
    }

    private void ShowCharacters()
    {
        foreach (var card in _characterList.GetChildren())
        {
            card.QueueFree();
        }

        var slotNames = _repository.ListSlots();
        foreach (var slotName in slotNames)
        {
            AddCard(slotName);
        }

        _statusLabel.Text = slotNames.Count == 0 ? Localize("Crie seu primeiro personagem ao lado.") : string.Empty;
        _createButton.Disabled = slotNames.Count >= MaximumCharacterCount;
    }

    private void AddCard(string slotName)
    {
        if (_repository.Find(slotName) is not { } save)
        {
            return;
        }

        var card = new CharacterCard();
        card.Display(save, _catalog);
        card.PlayRequested += () => Play(slotName);
        card.DeletionConfirmed += () => Delete(slotName);
        _characterList.AddChild(card);
    }

    private async void CreateCharacter()
    {
        var characterName = _nameField.Text.Trim();
        if (characterName.Length == 0)
        {
            _statusLabel.Text = Localize("Dê um nome ao personagem.");
            _nameField.GrabFocus();
            return;
        }

        if (_createButton.Disabled)
        {
            return;
        }

        if (GameSession.Link is { } link)
        {
            await CreateOnlineAsync(link, characterName);
            return;
        }

        var slotName = Guid.NewGuid().ToString("N");
        _repository.Store(slotName, new CharacterFactory(_catalog, new Random()).Create(characterName, _selectedClass));
        Play(slotName);
    }

    private async Task CreateOnlineAsync(OnlineLink link, string characterName)
    {
        _createButton.Disabled = true;
        var outcome = await link.RunAsync(null, new CreateCharacter(characterName, _selectedClass.Id));
        if (!IsInsideTree())
        {
            return;
        }

        if (outcome.CreatedCharacterId is { } characterId)
        {
            Play(characterId.ToString("N"));
            return;
        }

        _createButton.Disabled = false;
        _statusLabel.Text = outcome.FailureReason;
    }

    private void Delete(string slotName)
    {
        _repository.Archive(slotName);
        Callable.From(ShowCharacters).CallDeferred();
    }

    private void Play(string slotName)
    {
        GameSession.SlotName = slotName;
        GameSession.OpenScene(GetTree(), GameSession.GameScenePath);
    }
}
