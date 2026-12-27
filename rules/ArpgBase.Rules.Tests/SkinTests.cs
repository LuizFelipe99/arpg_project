using ArpgBase.Core;
using ArpgBase.Players;
using Xunit;

namespace ArpgBase.Rules.Tests;

public sealed class SkinTests
{
    private const int MinimumSkinsPerClass = 4;

    private static readonly GameCatalog Catalog = new();

    public static TheoryData<string> ClassIds => [.. Catalog.Classes.Select(characterClass => characterClass.Id)];

    [Theory]
    [MemberData(nameof(ClassIds))]
    public void EveryClassStartsWithItsOwnSkin(string classId)
    {
        var character = CreateCharacter(classId, null);

        Assert.Equal(character.Class.TitleSkinId, character.Skin.Id);
        Assert.True(character.Skins.Options.Count >= MinimumSkinsPerClass);
    }

    [Theory]
    [MemberData(nameof(ClassIds))]
    public void AWornSkinIsSaved(string classId)
    {
        var character = CreateCharacter(classId, null);

        Assert.All(character.Skins.Options, skin =>
        {
            character.Skins.Wear(skin);
            Assert.Equal(skin.Id, CreateCharacter(classId, character.ToSave().SkinId).Skin.Id);
        });
    }

    [Theory]
    [InlineData("arcanist", "warrior_sun")]
    [InlineData("viking", "archer_elf")]
    [InlineData("volley", "mage_void")]
    public void ASkinFromAnotherFamilyIsNotWorn(string classId, string skinId)
    {
        var character = CreateCharacter(classId, skinId);

        Assert.Equal(character.Class.TitleSkinId, character.Skin.Id);
    }

    private static Character CreateCharacter(string classId, string? skinId)
    {
        var save = new CharacterFactory(Catalog, new Random(1)).Create("Teste", Catalog.GetClassOrDefault(classId));
        return new Character(save with { SkinId = skinId }, Catalog);
    }
}
