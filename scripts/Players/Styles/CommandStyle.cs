namespace ArpgBase.Players.Styles;

public sealed class CommandStyle(CombatStyleDefinition definition) : CombatStyle(definition)
{
    public override void Advance(StyleMoment moment)
    {
    }

    public override void Observe(StyleSurroundings surroundings) => SetCharge(surroundings.MinionCount);
}
