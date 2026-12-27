using Godot;

namespace ArpgBase.Enemies;

public partial class TrainingDummy : Enemy
{
    private const float LabelWidth = 320f;
    private const float NameBaseline = -95f;
    private const float GroupBaseline = -150f;
    private const float HeadlineSpacing = 18f;
    private const int HeadlineFontSize = 20;
    private const int DetailFontSize = 13;

    private static readonly Color HeadlineColor = new(1f, 0.85f, 0.4f);
    private static readonly Color DetailColor = new(0.9f, 0.88f, 0.96f);

    private readonly DamageMeter _meter = new();

    private TrainingGroup? _group;
    private bool _showsGroupTotal;

    protected override bool ShowsHealthBar => false;

    public void Join(TrainingGroup group, bool showsGroupTotal)
    {
        _group = group;
        _showsGroupTotal = showsGroupTotal;
    }

    public override void Advance(IEnemyTarget target, EnemySteering steering, float elapsedSeconds)
    {
        _meter.Advance(elapsedSeconds);
        if (_showsGroupTotal)
        {
            _group!.Meter.Advance(elapsedSeconds);
        }

        UpdateAppearance(target, elapsedSeconds);
        QueueRedraw();
    }

    public override void _Draw()
    {
        base._Draw();
        if (_group is null)
        {
            DrawMeasurement(_meter, Localize("Boneco de treino"), NameBaseline);
            return;
        }

        if (_meter.HasMeasurement)
        {
            DrawCenteredText($"{_meter.DamagePerSecond:N0}", NameBaseline, DetailFontSize, HeadlineColor);
        }

        if (_showsGroupTotal)
        {
            DrawMeasurement(_group.Meter, Localize("Campo de treino: teste magias em área"), GroupBaseline);
        }
    }

    protected override void LoseHealth(float amount)
    {
        _meter.Register(amount);
        _group?.Register(this, amount);
    }

    private void DrawMeasurement(DamageMeter meter, string title, float baseline)
    {
        if (!meter.HasMeasurement)
        {
            DrawCenteredText(title, baseline, DetailFontSize, DetailColor);
            return;
        }

        var struckSummary = _group is null ? string.Empty : Localize($", {_group.StruckCount} alvos");
        DrawCenteredText(
            Localize($"DPS {meter.DamagePerSecond:N0}"), baseline - HeadlineSpacing, HeadlineFontSize, HeadlineColor);
        DrawCenteredText(
            Localize($"{meter.TotalDamage:N0} de dano em {meter.MeasuredSeconds:0.0} s{struckSummary}"),
            baseline,
            DetailFontSize,
            DetailColor);
    }

    private void DrawCenteredText(string text, float baseline, int fontSize, Color color)
    {
        var font = ThemeDB.FallbackFont;
        var position = new Vector2(-LabelWidth / 2f, baseline);
        DrawStringOutline(font, position, text, HorizontalAlignment.Center, LabelWidth, fontSize, 6, Colors.Black);
        DrawString(font, position, text, HorizontalAlignment.Center, LabelWidth, fontSize, color);
    }
}
