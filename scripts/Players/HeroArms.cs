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
    private const float AimingEngagement = 0.5f;

    private static readonly Color ShieldBackShade = new(0.62f, 0.62f, 0.66f);

    private readonly Node _hero;
    private readonly HeroGripRules _rules;
    private readonly HeroArm _farShoulder = new(1) { Visible = false, ShowBehindParent = true };
    private readonly HeroArm _off = new(1) { Visible = false };
    private readonly HeroArm _main = new(0) { Visible = false };
    private readonly BowString _bowString = new() { Visible = false };
    private readonly HeroArm[] _parts;

    private SkinDefinition _skin = null!;
    private HeroRig? _rig;
    private HeroGrip? _grip;
    private Texture2D? _weaponArt;
    private Texture2D? _edgeOnArt;
    private HeroHold _hold;

    public HeroArms(Node hero, HeroGripRules rules)
    {
        _hero = hero;
        _rules = rules;
        _hold = rules.GetHold(null);
        _parts = [_farShoulder, _off, _main];
        _farShoulder.ShowOnlyShoulder();
        _off.Weapon.AddChild(_bowString);
        foreach (var part in _parts)
        {
            hero.AddChild(part);
        }
    }

    private HeroArm Carrier => _hold.IsOffHanded ? _off : _main;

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
        _main.Weapon.Visible = _grip is not null && !_hold.IsOffHanded;
        _off.Weapon.Visible = _grip is not null && _hold.IsOffHanded;
        _bowString.Wear(_grip);
        _off.Shield.Visible = shield is not null;
        if (_grip is not null)
        {
            var artPath = $"{_skin.WeaponFolder}/{weapon!.IconPath.GetFile()}";
            _weaponArt = GD.Load<Texture2D>(artPath);
            _edgeOnArt = _hold.IsOffHanded ? GD.Load<Texture2D>($"{artPath.GetBaseName()}_front.png") : null;
            Carrier.Weapon.Texture = _weaponArt;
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
        var aim = FindAim(frame, state);
        var shoulders = _rig.GetShoulders(view, state.IsWalking, state.FrameIndex);
        var pose = _hold.IsOffHanded
            ? PlaceBow(shoulders, view, state, aim)
            : PlaceMainWeapon(shoulders, view, state, aim);
        PlaceLayers(view, state);
        _farShoulder.CopyShoulder(view.IsMirrored ? _main : _off);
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

    private HeroHandPose PlaceMainWeapon(HeroShoulders shoulders, HeroView view, HeroArmsState state, HeroAim aim)
    {
        var pose = HeroHandPose.Blend(
            _hold.Rest(shoulders, view, state.Swing),
            _hold.Aim(shoulders, view, aim, _rig!.ArmLength),
            state.Engagement);
        var bend = BendTowards(shoulders.Main, pose.Hand, view.MainElbowSide, state.Engagement);
        pose = pose with { Hand = bend.Hand };
        _main.Bend(bend, pose.Angle);
        PlaceWeapon(pose);
        PlaceOffArm(shoulders.Off, view, pose, state, aim);
        return pose;
    }

    private HeroHandPose PlaceBow(HeroShoulders shoulders, HeroView view, HeroArmsState state, HeroAim aim)
    {
        var stance = _rules.GetBowStance(view);
        var rest = _hold.Rest(shoulders, view, state.Swing);
        var aimed = stance.Aim(shoulders, aim);
        var turned = view.IsMirrored
            ? HeroBowStance.LeanTowardsBow(shoulders, aimed.Hand, _rig!.ArmLength, state.Engagement)
            : stance.TurnShoulders(shoulders, state.Engagement);
        var pose = HeroHandPose.Blend(
            view.IsMirrored ? HeroBowStance.RestNear(rest, state.Swing) : stance.Rest(rest, state.Swing),
            aimed,
            state.Engagement);
        var elbowSide = Mathf.Lerp(1f, stance.BowElbow, state.Engagement);
        var bend = HeroArmBend.Reach(turned.Off, pose.Hand, _rig!.ArmSegment, elbowSide);
        pose = pose with { Hand = bend.Hand };
        _off.Bend(bend, pose.Angle);
        PlaceWeapon(pose);
        var isEdgeOn = stance.IsEdgeOn && IsAiming(state);
        _off.Weapon.Texture = isEdgeOn ? _edgeOnArt : _weaponArt;
        var restNock = _off.Weapon.Transform * _grip!.String!.FindMiddle(_grip, isEdgeOn);
        var nock = stance.FindNock(restNock, shoulders, aim.Draw);
        var pull = PlacePullArm(turned.Main, view, pose, state, nock, stance.PullElbow);
        _bowString.Pull(_off.Weapon.Transform.AffineInverse() * pull, state.Hold * state.Engagement, isEdgeOn);
        ShowShield(view);
        return pose;
    }

    private static bool IsAiming(HeroArmsState state) => state.Engagement >= AimingEngagement;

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

    private void PlaceBowLayers(HeroView view, HeroArmsState state)
    {
        PutInFront(view.IsMirrored && !IsAiming(state) ? _off : _main);
        if (view.IsMirrored)
        {
            PlaceNearBowLayers(view, state);
            return;
        }

        var isBowBehind = view.HasMainArmBehind || (view.IsAway && !IsAiming(state));
        var isShoulderBehind = !isBowBehind && view.Index > 0;
        _off.ShowBehindParent = isBowBehind;
        _main.ShowBehindParent = view.HasMainArmBehind;
        PlaceFarShoulder(_off, _main, isShoulderBehind);
    }

    private void PlaceNearBowLayers(HeroView view, HeroArmsState state)
    {
        var isPullArmBehind = view.IsAway || !IsAiming(state);
        _off.ShowBehindParent = false;
        _main.ShowBehindParent = isPullArmBehind;
        PlaceFarShoulder(_main, _off, !isPullArmBehind);
    }

    private void PlaceFarShoulder(HeroArm far, HeroArm near, bool isBehindBody)
    {
        near.HideShoulder(false);
        far.HideShoulder(isBehindBody);
        _farShoulder.Visible = isBehindBody;
    }

    private void PlaceLayers(HeroView view, HeroArmsState state)
    {
        if (_hold.IsOffHanded)
        {
            PlaceBowLayers(view, state);
            return;
        }

        PutInFront(_hold.IsTwoHanded || view.IsMirrored ? _off : _main);
        var isMainBehind = IsMainArmBehind(view, state);
        var isOffBehind = _hold.IsTwoHanded ? isMainBehind : IsOffArmBehind(view, state);
        _main.ShowBehindParent = isMainBehind;
        _off.ShowBehindParent = isOffBehind;
        if (view.IsMirrored)
        {
            PlaceFarShoulder(_main, _off, view.HasFarShoulderBehind && !isMainBehind);
            return;
        }

        PlaceFarShoulder(_off, _main, view.HasFarShoulderBehind && !isOffBehind);
    }

    private bool IsOffArmBehind(HeroView view, HeroArmsState state)
    {
        return view.HasOffArmBehind || (!view.IsMirrored && view.HasFarShoulderBehind && !IsOffHandBusy(state));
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
            aimAngle, Mathf.AngleDifference(aimAngle, weaponAngle), state.Reach / _skin.BodyScale, state.Rise, state.Draw);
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
            Carrier.Weapon.Transform = _grip.PlaceArt(pose, _skin.WeaponScale / _skin.BodyScale);
        }
    }

    private Vector2 PlacePullArm(
        Vector2 shoulder, HeroView view, HeroHandPose bow, HeroArmsState state, Vector2 nock, float pullElbowSide)
    {
        var target = FindHangingHand(shoulder, view, state.Swing, -view.MainSide).Lerp(nock, state.Engagement);
        var elbowSide = Mathf.Lerp(view.MainElbowSide, pullElbowSide, state.Engagement);
        var bend = HeroArmBend.Reach(shoulder, target, _rig!.ArmSegment, elbowSide);
        var forearmAngle = (bend.Hand - bend.Elbow).Angle();
        _main.Bend(bend, Mathf.LerpAngle(forearmAngle, bow.Angle, state.Engagement));
        return bend.Hand;
    }

    private Vector2 FindHangingHand(Vector2 shoulder, HeroView view, float swing, float outward)
    {
        var sway = swing * outward * FreeHandSway;
        return shoulder + new Vector2(
            view.Side * (sway - 2f) + view.Front * outward * 5f,
            _rig!.ArmLength * FreeHandDrop + view.Front * sway * 0.3f);
    }

    private void PlaceOffArm(Vector2 shoulder, HeroView view, HeroHandPose main, HeroArmsState state, HeroAim aim)
    {
        var free = FindFreeHand(shoulder, view, state, aim);
        var support = FindSupportStrength(state.Engagement);
        var target = support > 0f ? free.Lerp(FindSupportPoint(main), support) : free;
        var bend = BendTowards(shoulder, target, view.OffElbowSide, state.Engagement);
        var forearmAngle = (bend.Hand - bend.Elbow).Angle();
        _off.Bend(bend, Mathf.LerpAngle(forearmAngle, main.Angle, support));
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
            return FindHangingHand(shoulder, view, state.Swing, view.MainSide).Lerp(FindBracedHand(shoulder, aim), state.Engagement);
        }

        var guard = shoulder + new Vector2(view.Side * (20f + state.Swing * view.MainSide * 3f) + view.Front * 2f, 28f + view.Front * 4f);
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
        var isBackShown = view.IsAway && !view.IsMirrored;
        _off.Shield.ShowBehindParent = isBackShown || _hold.IsOffHanded;
        _off.Shield.SelfModulate = isBackShown ? ShieldBackShade : Colors.White;
    }

    private bool IsMainArmBehind(HeroView view, HeroArmsState state)
    {
        if (view.IsMirrored && !_hold.IsTwoHanded)
        {
            return view.HasMainArmBehind || (view.HasFarShoulderBehind && _grip is null);
        }

        return state.Engagement < 0.5f
            ? view.HasMainArmBehind && view.IsAway
            : view.IsAway && Mathf.Sin(state.WeaponAngle) < LowestAwayReach;
    }
}
