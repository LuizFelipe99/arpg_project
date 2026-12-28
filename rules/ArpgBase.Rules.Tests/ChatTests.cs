using ArpgBase.Actions;
using ArpgBase.Authority;
using ArpgBase.Chat;
using ArpgBase.Core;
using ArpgBase.Items;
using Xunit;

namespace ArpgBase.Rules.Tests;

public sealed class ChatTests
{
    private static readonly DateTimeOffset Start = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData("  oi, tudo bem?  ", "oi, tudo bem?")]
    [InlineData("linha 1\nlinha 2", "linha 1 linha 2")]
    [InlineData("a\u202Eb\u200Bc", "abc")]
    [InlineData("[b]ação[/b] 😀", "[b]ação[/b] 😀")]
    public void TextIsCleaned(string text, string expected)
    {
        Assert.Equal(expected, ChatText.Clean(text));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  \n ")]
    [InlineData("\u200B\u202E")]
    public void EmptyTextIsNotAMessage(string text)
    {
        Assert.Null(ChatText.Clean(text));
    }

    [Fact]
    public void LongTextIsCutWithoutBreakingACharacter()
    {
        var text = ChatText.Clean(new string('a', ChatText.MaximumLength - 1) + "😀");

        Assert.Equal(new string('a', ChatText.MaximumLength - 1), text);
    }

    [Fact]
    public void AnItemTakesThePlaceOfItsNameInTheText()
    {
        var label = ChatItemMark.CreateLabel("Machado Real");

        Assert.Equal($"vendo {ChatItemMark.Mark} barato", ChatItemMark.Attach("vendo [Machado Real] barato", label));
        Assert.Null(ChatItemMark.Attach("vendo [Machado] barato", label));
    }

    [Theory]
    [InlineData("vendo \uFFFC e \uFFFC", true, "vendo \uFFFC e")]
    [InlineData("vendo \uFFFC", false, "vendo")]
    [InlineData("\uFFFC", true, "\uFFFC")]
    [InlineData("\uFFFC", false, null)]
    public void OnlyOneItemMarkIsKept(string text, bool hasItem, string? expected)
    {
        Assert.Equal(expected, ChatItemMark.Clean(text, hasItem));
    }

    [Fact]
    public void OnlyUniqueAndProfaneDropsAreAnnounced()
    {
        var catalog = new GameCatalog();
        var lootGenerator = new LootGenerator(catalog, new Random(1));
        var baseItem = catalog.Items.First(item => !item.IsExclusive);
        var uniqueItem = lootGenerator.Create(catalog.Items.First(item => item.IsUnique), catalog.UniqueRarity, 40);
        var otherItems = catalog.Rarities
            .Where(rarity => !rarity.IsUnique)
            .ToDictionary(rarity => rarity.Id, rarity => lootGenerator.Create(baseItem, rarity, 40));
        var bundle = new LootBundle { Items = [new LootItem(uniqueItem), .. otherItems.Values.Select(item => new LootItem(item))] };

        var announcedItems = new DropHerald(catalog).FindAnnouncedItems(ActionOutcome.Complete() with { Loot = [bundle] });

        Assert.Equal([uniqueItem, otherItems["profane"]], announcedItems);
    }

    [Theory]
    [InlineData("Thorin", "Thorin (luiz)")]
    [InlineData("Tho\uFFFCrin", "Thorin (luiz)")]
    [InlineData("\u200B", "luiz")]
    [InlineData(null, "luiz")]
    public void TheFinderIsTheHeroWithTheAccountName(string? characterName, string expected)
    {
        Assert.Equal(expected, DropHerald.DescribeFinder(characterName, "luiz"));
    }

    [Fact]
    public void AFloodIsStoppedAndThePaceComesBack()
    {
        var pace = new ChatPace();
        for (var message = 0; message < ChatPace.MaximumMessages; message++)
        {
            Assert.True(pace.TrySend(Start));
        }

        Assert.False(pace.TrySend(Start.AddSeconds(1)));
        Assert.True(pace.TrySend(Start + ChatPace.Window));
    }

    [Fact]
    public void TradeTakesOneMessageAndTellsTheWait()
    {
        var pace = ChatPace.CreateForTrade();
        Assert.Equal(TimeSpan.Zero, pace.FindWait(Start));
        Assert.True(pace.TrySend(Start));

        Assert.False(pace.TrySend(Start.AddSeconds(29)));
        Assert.Equal(18, ChatPace.CountSeconds(pace.FindWait(Start.AddSeconds(12.5))));
        Assert.Equal(TimeSpan.Zero, pace.FindWait(Start + ChatPace.TradeInterval));
        Assert.True(pace.TrySend(Start + ChatPace.TradeInterval));
    }
}
