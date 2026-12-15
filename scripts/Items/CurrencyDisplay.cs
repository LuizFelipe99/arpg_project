namespace ArpgBase.Items;

public sealed record CurrencyDisplay(string Id, string Name, string Description, string IconPath)
{
    public static CurrencyDisplay FromEssence(EssenceDefinition essence)
    {
        return new CurrencyDisplay(essence.Id, essence.Name, essence.Description, essence.IconPath);
    }

    public static CurrencyDisplay FromGem(GemDefinition gem)
    {
        return new CurrencyDisplay(gem.Id, gem.Name, StatFormatter.GetLabel(gem.Type.Stat), gem.IconPath);
    }
}
