using Godot;

namespace ArpgBase.Combat.Hazards;

public sealed class CoolingTanksHazard(IReadOnlyList<Vector2> tanks, float reach, float refillSeconds) : IHazard
{
    private const float BasinRadius = 62f;
    private const float Flattening = 0.55f;
    private const int SteamPuffCount = 5;

    private static readonly Color StoneColor = new(0.36f, 0.33f, 0.36f);
    private static readonly Color EmptyColor = new(0.12f, 0.1f, 0.12f);
    private static readonly Color WaterColor = new(0.2f, 0.62f, 0.86f);
    private static readonly Color SteamColor = new(0.92f, 0.95f, 1f);

    private readonly float[] _emptySeconds = new float[tanks.Count];
    private float _elapsedSeconds;

    public bool Advance(HazardField field, float elapsedSeconds)
    {
        _elapsedSeconds += elapsedSeconds;
        for (var tankIndex = 0; tankIndex < tanks.Count; tankIndex++)
        {
            _emptySeconds[tankIndex] = Mathf.Max(0f, _emptySeconds[tankIndex] - elapsedSeconds);
            var isUsed = _emptySeconds[tankIndex] <= 0f && field.TryCoolBossAt(tanks[tankIndex], reach);
            if (!isUsed)
            {
                continue;
            }

            _emptySeconds[tankIndex] = refillSeconds;
            field.Effects.EmitBurst(tanks[tankIndex], SteamColor, 26, 260f);
        }

        return !field.HasLivingBoss;
    }

    public void Draw(HazardField field)
    {
        for (var tankIndex = 0; tankIndex < tanks.Count; tankIndex++)
        {
            DrawTank(field, tanks[tankIndex], 1f - _emptySeconds[tankIndex] / refillSeconds);
        }

        field.DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
    }

    public HazardMessage Describe() => HazardMessage.Of(HazardKind.CoolingTanks, [.. tanks], reach, refillSeconds);

    private void DrawTank(HazardField field, Vector2 tank, float level)
    {
        var isFull = level >= 1f;
        field.DrawSetTransform(tank, 0f, new Vector2(1f, Flattening));
        if (isFull)
        {
            field.DrawArc(Vector2.Zero, reach, 0f, Mathf.Tau, 48, new Color(HazardField.SafeColor, 0.7f), 4f);
        }

        field.DrawCircle(new Vector2(0f, 10f), BasinRadius, StoneColor.Darkened(0.4f));
        field.DrawCircle(Vector2.Zero, BasinRadius, StoneColor);
        field.DrawCircle(Vector2.Zero, BasinRadius * 0.82f, EmptyColor);
        field.DrawCircle(Vector2.Zero, BasinRadius * 0.82f * Mathf.Sqrt(level), new Color(WaterColor, isFull ? 0.95f : 0.45f));
        if (isFull)
        {
            var ripple = Mathf.PosMod(_elapsedSeconds * 0.6f, 1f);
            field.DrawArc(
                Vector2.Zero, BasinRadius * 0.75f * ripple, 0f, Mathf.Tau, 32, new Color(1f, 1f, 1f, 0.5f * (1f - ripple)), 3f);
            return;
        }

        DrawSteam(field, tank, level);
    }

    private void DrawSteam(HazardField field, Vector2 tank, float level)
    {
        field.DrawSetTransform(tank, 0f, Vector2.One);
        for (var puffIndex = 0; puffIndex < SteamPuffCount; puffIndex++)
        {
            var progress = Mathf.PosMod(_elapsedSeconds * 0.5f + puffIndex / (float)SteamPuffCount, 1f);
            var offset = new Vector2(Mathf.Sin(puffIndex * 2.4f + progress * 3f) * 24f, -progress * 90f);
            field.DrawCircle(offset, 10f + 16f * progress, new Color(SteamColor, 0.28f * (1f - progress) * (1f - level)));
        }
    }
}
