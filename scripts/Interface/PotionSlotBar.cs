using ArpgBase.Core;
using ArpgBase.Items;
using ArpgBase.Players;
using Godot;

namespace ArpgBase.Interface;

public partial class PotionSlotBar : HBoxContainer
{
    private static string EmptyChoiceText => Localize("Vazio");
    private static string ChangeHint => Localize("Clique: trocar a poção desta tecla.");
    private static string EmptySlotText => Localize("Espaço vazio.");

    private static readonly Vector2 SlotSize = new(52f, 52f);

    private readonly List<PotionSlotButton> _slotButtons = [];
    private readonly List<string?> _shownChoiceIds = [];
    private readonly PopupMenu _choiceMenu = new();

    private Character _character = null!;
    private GameCatalog _catalog = null!;
    private int _editedSlotIndex;

    private PotionBelt Belt => _character.PotionBelt;

    public void Initialize(Character character, GameCatalog catalog)
    {
        _character = character;
        _catalog = catalog;
        Alignment = AlignmentMode.Center;
        AddThemeConstantOverride("separation", 10);
        for (var slotIndex = 0; slotIndex < PotionBelt.SlotCount; slotIndex++)
        {
            AddChild(CreateSlotButton(slotIndex));
        }

        _choiceMenu.AddThemeConstantOverride("icon_max_width", 24);
        _choiceMenu.IdPressed += choiceIndex => Belt.Assign(_editedSlotIndex, _shownChoiceIds[(int)choiceIndex]);
        AddChild(_choiceMenu);
    }

    public void Display()
    {
        for (var slotIndex = 0; slotIndex < _slotButtons.Count; slotIndex++)
        {
            DisplaySlot(_slotButtons[slotIndex], Belt.GetSlotId(slotIndex));
        }
    }

    private PotionSlotButton CreateSlotButton(int slotIndex)
    {
        var slotButton = new PotionSlotButton();
        slotButton.Initialize(PotionInput.KeyNames[slotIndex], SlotSize);
        slotButton.Pressed += () => OpenChoices(slotIndex);
        _slotButtons.Add(slotButton);
        return slotButton;
    }

    private void DisplaySlot(PotionSlotButton slotButton, string? potionId)
    {
        if (potionId is null)
        {
            slotButton.Display(null, string.Empty, true, $"{EmptySlotText}\n{ChangeHint}");
            return;
        }

        if (FindBasicPotion(potionId) is { } basicPotion)
        {
            var count = _character.CountPotions(basicPotion.Type);
            var capacity = _character.GetPotionCapacity(basicPotion);
            var basicTooltip = Localize($"{basicPotion.Name}: {count} de {capacity}\n{ChangeHint}");
            slotButton.Display(LoadIcon(potionId), $"{count}/{capacity}", count == 0, basicTooltip);
            return;
        }

        var effectPotion = Belt.Rules.Find(potionId)!;
        var uses = Belt.CountUses(effectPotion);
        slotButton.Display(LoadIcon(potionId), $"{uses}", uses == 0, DescribeEffectPotion(effectPotion));
    }

    private string DescribeEffectPotion(EffectPotionDefinition potion)
    {
        var remainingSeconds = Belt.GetRemainingSeconds(potion);
        var activeLine = remainingSeconds > 0f ? Localize($"\nAtiva: mais {remainingSeconds:0} s") : string.Empty;
        return Localize($"{potion.Name}: {EffectPotionTexts.DescribeEffect(potion)} por {potion.Duration:0} s{activeLine}\n"
            + $"{Belt.CountUses(potion)} usos ({Belt.CountCharges(potion)}/{Belt.Rules.MaximumCharges} cargas)\n"
            + $"Só faz efeito quando usada pela tecla, não por estar aqui.\n")
            + ChangeHint;
    }

    private void OpenChoices(int slotIndex)
    {
        _editedSlotIndex = slotIndex;
        _choiceMenu.Clear();
        _shownChoiceIds.Clear();
        AddChoice(null);
        foreach (var choiceId in Belt.Choices)
        {
            AddChoice(choiceId);
        }

        var slotButton = _slotButtons[slotIndex];
        _choiceMenu.Position = (Vector2I)(slotButton.GetScreenPosition() + new Vector2(0f, slotButton.Size.Y));
        _choiceMenu.Popup();
    }

    private void AddChoice(string? choiceId)
    {
        var choiceIndex = _shownChoiceIds.Count;
        _shownChoiceIds.Add(choiceId);
        if (choiceId is null)
        {
            _choiceMenu.AddItem(EmptyChoiceText, choiceIndex);
            return;
        }

        _choiceMenu.AddIconItem(LoadIcon(choiceId), FindName(choiceId), choiceIndex);
    }

    private string FindName(string choiceId) => FindBasicPotion(choiceId)?.Name ?? Belt.Rules.Find(choiceId)!.Name;

    private Texture2D LoadIcon(string choiceId)
    {
        return GD.Load<Texture2D>(FindBasicPotion(choiceId)?.IconPath ?? Belt.Rules.Find(choiceId)!.IconPath);
    }

    private PotionDefinition? FindBasicPotion(string choiceId) => choiceId switch
    {
        PotionBelt.HealthId => _catalog.GetPotion(PotionType.Health),
        PotionBelt.ManaId => _catalog.GetPotion(PotionType.Mana),
        _ => null
    };
}
