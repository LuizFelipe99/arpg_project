namespace ArpgBase.Players.Styles;

public sealed class BarrageStyle(CombatStyleDefinition definition) : CombatStyle(definition)
{
    public override void RecordStrike(StrikeTarget target) => Gain(1f);
}
