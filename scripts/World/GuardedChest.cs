using ArpgBase.Core;
using ArpgBase.Enemies;
using ArpgBase.Items;
using Godot;

namespace ArpgBase.World;

public enum GuardedChestState
{
    Closed,
    Fighting,
    Opened
}

public readonly record struct GuardedChestProgress(GuardedChestState State, int CalledWaves);

public partial class GuardedChest : MapMechanicSite
{
    private const float SpriteScale = 3f / ArtResolution.SpriteDensity;
    private const float GroundOffset = 6f;
    private const float GlowRadius = 44f;
    private const float TitleWidth = 260f;
    private const float ShakeSeconds = 0.3f;
    private const float ShakeDistance = 3f;
    private const float ShakeSpeed = 70f;

    private readonly List<Enemy> _waveEnemies = [];

    private GuardedChestRules _rules = null!;
    private StrongboxTier _tier = null!;

    public override string? RarityId => _tier.RarityId;
    private Func<int, IReadOnlyList<Enemy>> _summonWave = null!;
    private Action<Vector2> _grantReward = null!;
    private Sprite2D _body = null!;
    private Color _rarityColor;
    private int _calledWaves;
    private float _nextWaveCountdown;
    private float _shakeSecondsLeft;
    private float _bodyRestX;
    private Func<bool> _isPaused = null!;
    private bool _isMirror;

    public event Action<GuardedChest>? ProgressChanged;
    public event Action<GuardedChest>? OpeningRequested;

    public int NetworkId { get; set; }
    public GuardedChestState State { get; private set; }
    public GuardedChestProgress Progress => new(State, _calledWaves);

    public void Prepare(
        GuardedChestRules rules,
        StrongboxTier tier,
        RarityDefinition rarity,
        Color markerColor,
        Func<int, IReadOnlyList<Enemy>> summonWave,
        Action<Vector2> grantReward,
        Func<bool> isPaused)
    {
        _summonWave = summonWave;
        _grantReward = grantReward;
        _isPaused = isPaused;
        Dress(rules, tier, rarity, markerColor);
        Interacted += Open;
    }

    public void PrepareMirror(GuardedChestRules rules, StrongboxTier tier, RarityDefinition rarity, Color markerColor)
    {
        _isMirror = true;
        Dress(rules, tier, rarity, markerColor);
        Interacted += RequestOpening;
    }

    public void Restore(GuardedChestProgress progress)
    {
        State = progress.State;
        _calledWaves = progress.CalledWaves;
        ShowProgress();
    }

    public void Follow(GuardedChestProgress progress)
    {
        if (progress == Progress)
        {
            return;
        }

        var hasNewWave = progress.CalledWaves > _calledWaves;
        var hasJustOpened = progress.State == GuardedChestState.Opened && State != GuardedChestState.Opened;
        Restore(progress);
        if (hasJustOpened)
        {
            Explode();
            ReportCompletion();
            return;
        }

        if (hasNewWave)
        {
            ReleaseWave();
        }
    }

    public void Open()
    {
        if (_isMirror || State != GuardedChestState.Closed)
        {
            return;
        }

        State = GuardedChestState.Fighting;
        _nextWaveCountdown = 0f;
        ShowProgress();
        ProgressChanged?.Invoke(this);
    }

    private void RequestOpening()
    {
        OpeningRequested?.Invoke(this);
    }

    private void Dress(GuardedChestRules rules, StrongboxTier tier, RarityDefinition rarity, Color markerColor)
    {
        _rules = rules;
        _tier = tier;
        _rarityColor = Color.FromHtml(rarity.ColorHex);
        var title = Localize($"Strongbox {rarity.Name}");
        BuildSite(markerColor, Localize($"[F] Abrir ({tier.WaveCount} ondas)"));
        PaintPrompt(_rarityColor);
        _body = CreateBody(tier.TexturePath);
        _bodyRestX = _body.Position.X;
        AddChild(_body);
        AddChild(CreateTitle(title, _body));
    }

    public override void _Process(double delta)
    {
        base._Process(delta);
        Shake((float)delta);
        if (_isMirror || State != GuardedChestState.Fighting || _isPaused())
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

        if (_calledWaves >= _tier.WaveCount)
        {
            Finish();
            return;
        }

        CallWave();
    }

    public override void _Draw()
    {
        var glowAlpha = State == GuardedChestState.Opened ? 0.06f : 0.2f + 0.06f * Mathf.Sin(ElapsedSeconds * 2f);
        DrawSetTransform(Vector2.Zero, 0f, new Vector2(1f, 0.55f));
        DrawCircle(Vector2.Zero, GlowRadius, new Color(_rarityColor, glowAlpha));
        DrawArc(Vector2.Zero, GlowRadius, 0f, Mathf.Tau, 40, new Color(_rarityColor, glowAlpha * 2f), 2f);
        DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
    }

    private static Sprite2D CreateBody(string texturePath)
    {
        var texture = GD.Load<Texture2D>(texturePath);
        return new Sprite2D
        {
            Texture = texture,
            Scale = Vector2.One * SpriteScale,
            Position = new Vector2(0f, GroundOffset - texture.GetHeight() * SpriteScale / 2f)
        };
    }

    private Label CreateTitle(string title, Sprite2D body)
    {
        var label = new Label
        {
            Text = title,
            ZIndex = 5,
            Position = new Vector2(-TitleWidth / 2f, GroundOffset - body.Texture.GetHeight() * SpriteScale - 26f),
            Size = new Vector2(TitleWidth, 24f),
            HorizontalAlignment = HorizontalAlignment.Center,
            MouseFilter = Control.MouseFilterEnum.Ignore
        };
        label.AddThemeColorOverride("font_color", _rarityColor);
        label.AddThemeColorOverride("font_outline_color", Colors.Black);
        label.AddThemeConstantOverride("outline_size", 6);
        label.AddThemeFontSizeOverride("font_size", 15);
        return label;
    }

    private void Shake(float elapsed)
    {
        if (_shakeSecondsLeft <= 0f)
        {
            return;
        }

        _shakeSecondsLeft = Mathf.Max(0f, _shakeSecondsLeft - elapsed);
        var strength = _shakeSecondsLeft / ShakeSeconds;
        _body.Position = _body.Position with { X = _bodyRestX + Mathf.Sin(_shakeSecondsLeft * ShakeSpeed) * ShakeDistance * strength };
    }

    private void ReleaseWave()
    {
        _shakeSecondsLeft = ShakeSeconds;
        var puff = new StrongboxBurst();
        AddChild(puff);
        puff.Puff();
    }

    private void CallWave()
    {
        ReleaseWave();
        _waveEnemies.AddRange(_summonWave(_calledWaves));
        _calledWaves++;
        _nextWaveCountdown = _rules.NextWaveDelaySeconds;
        ShowProgress();
        ProgressChanged?.Invoke(this);
    }

    private void ShowProgress()
    {
        if (State == GuardedChestState.Closed)
        {
            return;
        }

        Interacted -= Open;
        Interacted -= RequestOpening;
        if (State == GuardedChestState.Fighting)
        {
            SetPrompt(Localize($"Onda {Math.Max(1, _calledWaves)} de {_tier.WaveCount}"));
            return;
        }

        IsMarked = false;
        _body.Texture = GD.Load<Texture2D>(_rules.BrokenTexturePath);
        SetPrompt(Localize("Strongbox destruído"));
    }

    private void Finish()
    {
        State = GuardedChestState.Opened;
        ShowProgress();
        Explode();
        _grantReward(GlobalPosition);
        ProgressChanged?.Invoke(this);
        ReportCompletion();
    }

    private void Explode()
    {
        var burst = new StrongboxBurst();
        AddChild(burst);
        burst.Burst(_rarityColor);
    }
}
