using ArpgBase.Enemies;
using Godot;

namespace ArpgBase.World;

public enum GuardedChestState
{
    Closed,
    Fighting,
    Opened
}

public partial class GuardedChest : MapMechanicSite
{
    private static readonly Color WoodColor = new(0.45f, 0.27f, 0.14f);
    private static readonly Color LidColor = new(0.36f, 0.21f, 0.1f);
    private static readonly Color TrimColor = new(0.95f, 0.78f, 0.32f);
    private static readonly Color OutlineColor = new(0.08f, 0.05f, 0.03f);

    private readonly List<Enemy> _waveEnemies = [];

    private GuardedChestRules _rules = null!;
    private Func<int, IReadOnlyList<Enemy>> _summonWave = null!;
    private Action<Vector2> _grantReward = null!;
    private int _calledWaves;
    private float _nextWaveCountdown;

    public GuardedChestState State { get; private set; }

    public void Prepare(
        GuardedChestRules rules,
        Color markerColor,
        Func<int, IReadOnlyList<Enemy>> summonWave,
        Action<Vector2> grantReward)
    {
        _rules = rules;
        _summonWave = summonWave;
        _grantReward = grantReward;
        BuildSite(markerColor, $"[F] Abrir o baú guardado ({rules.WaveCount} ondas)");
        Interacted += Open;
    }

    public override void _Process(double delta)
    {
        base._Process(delta);
        if (State != GuardedChestState.Fighting)
        {
            return;
        }

        _waveEnemies.RemoveAll(enemy => !IsInstanceValid(enemy) || !enemy.IsAlive);
        if (_waveEnemies.Count > 0)
        {
            return;
        }

        _nextWaveCountdown -= (float)delta;
        if (_nextWaveCountdown > 0f)
        {
            return;
        }

        if (_calledWaves >= _rules.WaveCount)
        {
            Finish();
            return;
        }

        CallWave();
    }

    public override void _Draw()
    {
        var glowAlpha = State == GuardedChestState.Opened ? 0.06f : 0.18f + 0.06f * Mathf.Sin(ElapsedSeconds * 2f);
        DrawCircle(Vector2.Zero, 38f, new Color(MarkerColor, glowAlpha));
        DrawRect(new Rect2(-24f, -20f, 48f, 30f), OutlineColor);
        DrawRect(new Rect2(-22f, -18f, 44f, 26f), WoodColor);
        DrawRect(new Rect2(-22f, -6f, 44f, 3f), TrimColor);
        DrawLid();
        DrawRect(new Rect2(-4f, -10f, 8f, 9f), TrimColor);
    }

    private void DrawLid()
    {
        if (State == GuardedChestState.Opened)
        {
            DrawRect(new Rect2(-24f, -40f, 48f, 18f), OutlineColor);
            DrawRect(new Rect2(-22f, -38f, 44f, 14f), LidColor);
            DrawRect(new Rect2(-18f, -16f, 36f, 6f), new Color(TrimColor, 0.8f));
            return;
        }

        DrawRect(new Rect2(-25f, -30f, 50f, 14f), OutlineColor);
        DrawRect(new Rect2(-23f, -28f, 46f, 10f), LidColor);
        DrawRect(new Rect2(-23f, -28f, 46f, 10f), TrimColor, false, 2f);
    }

    private void Open()
    {
        if (State != GuardedChestState.Closed)
        {
            return;
        }

        Interacted -= Open;
        State = GuardedChestState.Fighting;
        _nextWaveCountdown = 0f;
    }

    private void CallWave()
    {
        _waveEnemies.AddRange(_summonWave(_calledWaves));
        _calledWaves++;
        _nextWaveCountdown = _rules.NextWaveDelaySeconds;
        SetPrompt($"Onda {_calledWaves} de {_rules.WaveCount}");
    }

    private void Finish()
    {
        State = GuardedChestState.Opened;
        SetPrompt("Baú aberto");
        _grantReward(GlobalPosition);
    }
}
