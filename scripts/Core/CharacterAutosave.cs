using ArpgBase.Items;
using ArpgBase.Persistence;
using ArpgBase.Players;
using Godot;

namespace ArpgBase.Core;

public partial class CharacterAutosave : Node
{
    private const double SaveIntervalSeconds = 5d;
    private const double SoonSeconds = 1d;

    private readonly string _slotName = GameSession.SlotName;
    private readonly ICharacterRepository _repository = GameSession.Saves.Characters;

    private Character? _character;
    private bool _hasPendingChanges;
    private double _secondsSinceLastSave;

    public event Action? Saving;

    public Character LoadCharacter(GameCatalog catalog)
    {
        var save = _repository.Find(_slotName) ?? new CharacterSave();
        _character = new Character(PrepareSavedItems(save, catalog), catalog);
        _character.Changed += () => _hasPendingChanges = true;
        return _character;
    }

    public override void _Process(double delta)
    {
        _secondsSinceLastSave += delta;
        if (_secondsSinceLastSave < SaveIntervalSeconds)
        {
            return;
        }

        _secondsSinceLastSave = 0d;
        SaveEverything();
    }

    public override void _ExitTree()
    {
        SaveEverything();
    }

    public void SaveSoon()
    {
        _secondsSinceLastSave = Math.Max(_secondsSinceLastSave, SaveIntervalSeconds - SoonSeconds);
    }

    public void SavePendingChanges()
    {
        TrySavePendingChanges();
    }

    public bool TrySavePendingChanges()
    {
        if (!_hasPendingChanges || _character is null)
        {
            return true;
        }

        try
        {
            _repository.Store(_slotName, _character.ToSave());
            _hasPendingChanges = false;
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            GD.PushError($"Não foi possível salvar o personagem: {exception.Message}");
            return false;
        }
    }

    public void SaveEverything()
    {
        SavePendingChanges();
        Saving?.Invoke();
    }

    private static CharacterSave PrepareSavedItems(CharacterSave save, GameCatalog catalog)
    {
        var upgrader = new LegacyItemUpgrader(catalog);
        return save with
        {
            Inventory = save.Inventory.Where(catalog.Recognizes).Select(upgrader.Upgrade).ToList(),
            Equipment = save.Equipment
                .Where(entry => catalog.Recognizes(entry.Value))
                .ToDictionary(entry => entry.Key, entry => upgrader.Upgrade(entry.Value)),
            ReserveWeaponSet = (save.ReserveWeaponSet ?? [])
                .Where(entry => WeaponSet.Slots.Contains(entry.Key) && catalog.Recognizes(entry.Value))
                .ToDictionary(entry => entry.Key, entry => upgrader.Upgrade(entry.Value))
        };
    }
}
