using ArpgBase.Items;
using ArpgBase.Players.Motions;
using Godot;

namespace ArpgBase.Players;

public sealed class HeroArms
{
    private const float ShieldHeight = 82f;
    private const float ShieldNarrowing = 0.35f;
    private const float ShieldPush = 0.6f;
    private const float FreeHandSway = 14.4f;
    private const float FreeHandDrop = 0.94f;
    private const float BraceReach = 10f;
    private const float BracePull = 12f;
    private const float BraceDrop = 26f;
    private const float BraceDepth = 0.6f;
    private const float LowestAwayReach = 0.6f;

    private static readonly Color ShieldBackShade = new(0.62f, 0.62f, 0.66f);

    private readonly Node _hero;
    private readonly HeroGripRules _rules;
    private readonly HeroArm _farShoulder = new(1) { Visible = false, ShowBehindParent = true };
    private readonly HeroArm _off = new(1) { Visible = false };
    private readonly HeroArm _main = new(0) { Visible = false };
    private readonly HeroArm[] _parts;

    private SkinDefinition _skin = null!;
    private HeroRig? _rig;
    private HeroGrip? _grip;
    private HeroHold _hold;

    public HeroArms(Node hero, HeroGripRules rules)
    {
        _hero = hero;
        _rules = rules;
        _hold = rules.GetHold(null);
        _parts = [_farShoulder, _off, _main];
        _farShoulder.ShowOnlyShoulder();
        foreach (var part in _parts)
        {
            hero.AddChild(part);
        }
    }

    public bool IsWorn => _rig is not null;

    public Vector2 WorldHand { get; private set; }

    public float WorldAngle { get; private set; }

    public float WeaponLength => (_grip?.TipDistance ?? 0f) * _skin.WeaponScale;

    public void Wear(SkinDefinition skin, HeroRig? rig)
    {
        _skin = skin;
        _rig = rig;
        _main.Visible = IsWorn;
        _off.Visible = IsWorn;
        _farShoulder.Visible = false;
        if (skin.ArmsTexturePath is not { } armsPath)
        {
            return;
        }

        var arms = GD.Load<Texture2D>(armsPath);
        foreach (var part in _parts)
        {
            part.Wear(arms);
        }
    }

    public void Equip(ItemDefinition? weapon, ItemDefinition? shield)
    {
        _grip = weapon is null ? null : _rules.FindGrip(weapon.IconPath);
        _hold = _rules.GetHold(_grip);
        PutInFront(_hold.IsTwoHanded ? _off : _main);
        _main.Weapon.Visible = _grip is not null;
        _off.Shield.Visible = shield is not null;
        if (_grip is not null)
        {
            _main.Weapon.Texture = GD.Load<Texture2D>($"{_skin.WeaponFolder}/{weapon!.IconPath.GetFile()}");
        }

        if (shield is not null)
        {
            _off.Shield.Texture = GD.Load<Texture2D>(shield.IconPath);
        }
    }

    public void Advance(Sprite2D body, HeroFacing facing, HeroArmsState state)
    {
        if (_rig is null)
        {
            return;
        }

        var frame = PlaceFrame(body, facing.IsFlipped);
        var view = facing.View;
        var shoulders = _rig.GetShoulders(view, state.IsWalking, state.FrameIndex);
        var aim = FindAim(frame, state);
        var pose = HeroHandPose.Blend(
            _hold.Rest(shoulders, view, state.Swing),
            _hold.Aim(shoulders, view, aim, _rig.ArmLength),
            state.Engagement);
        var mainBend = BendTowards(shoulders.Main, pose.Hand, view.MainElbowSide, state.Engagement);
        pose = pose with { Hand = mainBend.Hand };
        _main.Bend(mainBend, pose.Angle);
        PlaceWeapon(pose);
        PlaceOffArm(shoulders.Off, view, pose, state, aim);
        PlaceLayers(view, state);
        foreach (var part in _parts)
        {
            part.Modulate = body.Modulate;
        }

        WorldHand = frame * pose.Hand;
        WorldAngle = frame.BasisXform(Vector2.FromAngle(pose.Angle)).Angle();
    }

    public void Lift(Vector2 lift)
    {
        foreach (var part in _parts)
        {
            part.Position += lift;
        }
    }

    private Transform2D PlaceFrame(Sprite2D body, bool isFlipped)
    {
        var scale = isFlipped ? new Vector2(-body.Scale.X, body.Scale.Y) : body.Scale;
        var frame = new Transform2D(body.Rotation, scale, 0f, body.Position);
        foreach (var part in _parts)
        {
            part.Transform = frame;
        }

        return frame;
    }

    private void PutInFront(HeroArm front)
    {
        var back = front == _main ? _off : _main;
        if (front.GetIndex() < back.GetIndex())
        {
            _hero.MoveChild(front, back.GetIndex());
        }
    }

    private void PlaceLayers(HeroView view, HeroArmsState state)
    {
        var isMainBehind = IsMainArmBehind(view, state);
        var isOffBehind = _hold.IsTwoHanded
            ? isMainBehind
            : view.HasOffArmBehind || (view.HasOffShoulderBehind && !IsOffHandBusy(state));
        var isShoulderBehind = view.HasOffShoulderBehind && !isOffBehind;
        _main.ShowBehindParent = isMainBehind;
        _off.ShowBehindParent = isOffBehind;
        _off.HideShoulder(isShoulderBehind);
        _farShoulder.Visible = isShoulderBehind;
    }

    private bool IsOffHandBusy(HeroArmsState state)
    {
        return _off.Shield.Visible || FindSupportStrength(state.Engagement) > 0.5f;
    }

    private HeroAim FindAim(Transform2D frame, HeroArmsState state)
    {
        var inverse = frame.AffineInverse();
        var aimAngle = inverse.BasisXform(Vector2.FromAngle(state.AimAngle)).Angle();
        var weaponAngle = inverse.BasisXform(Vector2.FromAngle(state.WeaponAngle)).Angle();
        return new HeroAim(
            aimAngle, Mathf.AngleDifference(aimAngle, weaponAngle), state.Reach / _skin.BodyScale, state.Rise);
    }

    private HeroArmBend BendTowards(Vector2 shoulder, Vector2 target, float restElbowSide, float engagement)
    {
        var elbowSide = Mathf.Lerp(restElbowSide, HeroArmBend.FindLowElbowSide(shoulder, target), engagement);
        return HeroArmBend.Reach(shoulder, target, _rig!.ArmSegment, elbowSide);
    }

    private void PlaceWeapon(HeroHandPose pose)
    {
        if (_grip is not null)
        {
            _main.Weapon.Transform = _grip.PlaceArt(pose, _skin.WeaponScale / _skin.BodyScale);
        }
    }

    private void PlaceOffArm(Vector2 shoulder, HeroView view, HeroHandPose main, HeroArmsState state, HeroAim aim)
    {
        var free = FindFreeHand(shoulder, view, state, aim);
        var support = FindSupportStrength(state.Engagement);
        var target = support > 0f ? free.Lerp(FindSupportPoint(main), support) : free;
        var bend = BendTowards(shoulder, target, view.OffElbowSide, state.Engagement);
        var forearmAngle = (bend.Hand - bend.Elbow).Angle();
        _off.Bend(bend, Mathf.LerpAngle(forearmAngle, main.Angle, support));
        _farShoulder.Bend(bend, 0f);
        ShowShield(view);
    }

    private float FindSupportStrength(float engagement)
    {
        if (_grip is not { HasSupport: true })
        {
            return 0f;
        }

        return _hold.IsTwoHanded ? 1f : engagement;
    }

    private Vector2 FindSupportPoint(HeroHandPose main)
    {
        var distance = _grip!.SupportDistance * _skin.WeaponScale / _skin.BodyScale;
        return main.Hand + Vector2.FromAngle(main.Angle) * distance;
    }

    private Vector2 FindFreeHand(Vector2 shoulder, HeroView view, HeroArmsState state, HeroAim aim)
    {
        if (!_off.Shield.Visible)
        {
            var sway = state.Swing * FreeHandSway;
            var hanging = shoulder + new Vector2(
                view.Side * (sway - 2f) + view.Front * 5f,
                _rig!.ArmLength * FreeHandDrop + view.Front * sway * 0.3f);
            return hanging.Lerp(FindBracedHand(shoulder, aim), state.Engagement);
        }

        var guard = shoulder + new Vector2(view.Side * (20f + state.Swing * 3f) + view.Front * 2f, 28f + view.Front * 4f);
        var pushed = shoulder + Vector2.FromAngle(aim.Angle) * _rig!.ArmLength * ShieldPush;
        return guard.Lerp(pushed, state.ShieldPush);
    }

    private static Vector2 FindBracedHand(Vector2 shoulder, HeroAim aim)
    {
        var reach = BraceReach - BracePull * Mathf.Sin(aim.Offset);
        return shoulder + Vector2.FromAngle(aim.Angle) * reach * new Vector2(1f, BraceDepth) + Vector2.Down * BraceDrop;
    }

    private void ShowShield(HeroView view)
    {
        if (!_off.Shield.Visible)
        {
            return;
        }

        var size = ShieldHeight / _off.Shield.Texture.GetHeight();
        _off.Shield.Scale = new Vector2(size * (1f - ShieldNarrowing * view.Side * view.Side), size);
        _off.Shield.ShowBehindParent = view.IsAway;
        _off.Shield.SelfModulate = view.IsAway ? ShieldBackShade : Colors.White;
    }

    private static bool IsMainArmBehind(HeroView view, HeroArmsState state)
    {
        return state.Engagement < 0.5f
            ? view.HasMainArmBehind
            : view.IsAway && Mathf.Sin(state.WeaponAngle) < LowestAwayReach;
    }
}
