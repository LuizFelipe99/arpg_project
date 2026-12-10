namespace ArpgBase.Persistence;

public interface ICharacterRepository
{
    IReadOnlyList<string> ListSlots();

    CharacterSave? Find(string slotName);

    void Store(string slotName, CharacterSave save);

    void Archive(string slotName);
}
