using Godot;

namespace ArpgBase.Players.Motions;

public readonly record struct HeroView(int Index, bool IsMirrored = false)
{
    public const int Count = 5;

    private const float HalfTurn = Mathf.Pi;

    public float Side => Mathf.Sin(HalfTurn * Index / (Count - 1));

    public float Front => Mathf.Cos(HalfTurn * Index / (Count - 1));

    public bool IsAway => Index > 2;

    public float MainSide => IsMirrored ? -1f : 1f;

    public bool HasMainArmBehind => IsMirrored ? HasFarArmBehind : Index == 4;

    public bool HasOffArmBehind => !IsMirrored && HasFarArmBehind;

    public bool HasFarShoulderBehind => Index == 1;

    private bool HasFarArmBehind => Index > 1;

    public float MainElbowSide => Index == 4 ? -1f : 1f;

    public float OffElbowSide => Index == 0 ? -1f : 1f;
}
