using ArpgBase.Items;
using ArpgBase.Players;
using Godot;

namespace ArpgBase.World;

public partial class Altar : MapMechanicSite
{
    private static readonly Color StoneColor = new(0.42f, 0.42f, 0.48f);
    private static readonly Color StoneShadeColor = new(0.3f, 0.3f, 0.36f);
    private static readonly Color OutlineColor = new(0.08f, 0.08f, 0.1f);

    private AltarOffer _offer = null!;
    private AltarRules _rules = null!;
    private Player? _visitor;

    public bool IsUsed { get; private set; }

    public void Prepare(AltarOffer offer, AltarRules rules, Color markerColor)
    {
        _offer = offer;
        _rules = rules;
        BuildSite(markerColor, DescribeOffer(offer, rules));
        PlayerApproached += player => _visitor = player;
        Interacted += Accept;
    }

    public override void _Draw()
    {
        DrawColoredPolygon([new(-26f, 10f), new(26f, 10f), new(18f, -8f), new(-18f, -8f)], OutlineColor);
        DrawColoredPolygon([new(-23f, 8f), new(23f, 8f), new(16f, -6f), new(-16f, -6f)], StoneColor);
        DrawRect(new Rect2(-12f, -30f, 24f, 24f), OutlineColor);
        DrawRect(new Rect2(-10f, -28f, 20f, 22f), StoneShadeColor);
        var orbAlpha = IsUsed ? 0.15f : 0.55f + 0.1f * Mathf.Sin(ElapsedSeconds * 1.5f);
        DrawCircle(new Vector2(0f, -40f), 13f, new Color(MarkerColor, orbAlpha * 0.35f));
        DrawCircle(new Vector2(0f, -40f), 8f, new Color(MarkerColor, orbAlpha));
    }

    private static string DescribeOffer(AltarOffer offer, AltarRules rules)
    {
        return Localize($"[F] {offer.Name}: {DescribeEffect(offer.Boon)} por {rules.DurationSeconds:0} s"
            + $"\nRisco: {DescribeEffect(offer.Bane)}");
    }

    private static string DescribeEffect(AltarEffect effect)
    {
        return $"{StatFormatter.DescribeBonus(effect.Stat, effect.Bonus)} {StatFormatter.GetLabel(effect.Stat)}";
    }

    private void Accept()
    {
        if (IsUsed || _visitor is null)
        {
            return;
        }

        IsUsed = true;
        IsMarked = false;
        Interacted -= Accept;
        ReportCompletion();
        _visitor.Character.PotionBelt.Bless(
        [
            CreateEffect("altar_boon", _offer.Boon, _rules.BoonColorHex),
            CreateEffect("altar_bane", _offer.Bane, _rules.BaneColorHex)
        ]);
        SetPrompt(Localize($"{_offer.Name}: usado"));
    }

    private EffectPotionDefinition CreateEffect(string id, AltarEffect effect, string colorHex)
    {
        return new EffectPotionDefinition(
            id, _offer.Name, effect.Stat, effect.Bonus, _rules.DurationSeconds, 0L, colorHex, effect.IconPath);
    }
}
