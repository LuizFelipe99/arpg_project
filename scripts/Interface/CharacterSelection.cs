using System.Globalization;
using ArpgBase.Core;
using ArpgBase.Persistence;
using ArpgBase.Players;
using Godot;

namespace ArpgBase.Interface;

public partial class CharacterSelection : Control
{
    private const int MaximumCharacterCount = 12;
    private const float ClassPortraitSize = 150f;

    private readonly ICharacterRepository _repository = GameSession.CreateRepository();
    private readonly Dictionary<CharacterClass, Button> _classButtons = [];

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
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("pt-BR");
        GameSettings.Apply();
        _catalog = new GameCatalog();
        foreach (var characterClass in _catalog.Classes)
        {
            AddClassButton(characterClass);
        }

        SelectClass(_catalog.Classes[^1]);
        _nameField.TextSubmitted += _ => CreateCharacter();
        _createButton.Pressed += CreateCharacter;
        ShowCharacters();
    }

    private void AddClassButton(CharacterClass characterClass)
    {
        var portrait = new CharacterPortrait();
        portrait.Display(_catalog.GetSkinOrDefault(null, characterClass), ClassPortraitSize);
        var nameLabel = new Label
        {
            Text = characterClass.Name,
            HorizontalAlignment = HorizontalAlignment.Center,
            MouseFilter = MouseFilterEnum.Ignore
        };
        nameLabel.AddThemeFontSizeOverride("font_size", 18);
        var familyLabel = new Label
        {
            Text = _catalog.GetFamily(characterClass).Name,
            HorizontalAlignment = HorizontalAlignment.Center,
            Modulate = new Color(1f, 1f, 1f, 0.6f),
            MouseFilter = MouseFilterEnum.Ignore
        };
        familyLabel.AddThemeFontSizeOverride("font_size", 12);
        var content = new VBoxContainer
        {
            Alignment = BoxContainer.AlignmentMode.Center,
            MouseFilter = MouseFilterEnum.Ignore
        };
        content.AddChild(portrait);
        content.AddChild(familyLabel);
        content.AddChild(nameLabel);

        var classButton = new Button { ToggleMode = true, CustomMinimumSize = new Vector2(190f, 212f) };
        classButton.AddChild(content);
        content.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        classButton.Pressed += () => SelectClass(characterClass);
        _classButtons[characterClass] = classButton;
        _classRow.AddChild(classButton);
    }

    private void SelectClass(CharacterClass characterClass)
    {
        _selectedClass = characterClass;
        _classDescriptionLabel.Text = characterClass.Description;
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

        _statusLabel.Text = slotNames.Count == 0 ? "Crie seu primeiro personagem ao lado." : string.Empty;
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

    private void CreateCharacter()
    {
        var characterName = _nameField.Text.Trim();
        if (characterName.Length == 0)
        {
            _statusLabel.Text = "Dê um nome ao personagem.";
            _nameField.GrabFocus();
            return;
        }

        if (_createButton.Disabled)
        {
            return;
        }

        var slotName = Guid.NewGuid().ToString("N");
        _repository.Store(slotName, new CharacterFactory(_catalog, new Random()).Create(characterName, _selectedClass));
        Play(slotName);
    }

    private void Delete(string slotName)
    {
        _repository.Archive(slotName);
        Callable.From(ShowCharacters).CallDeferred();
    }

    private void Play(string slotName)
    {
        GameSession.SlotName = slotName;
        GetTree().ChangeSceneToFile(GameSession.GameScenePath);
    }
}
