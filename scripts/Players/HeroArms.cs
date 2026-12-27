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

    private static readonly Color ShieldBackShade = new(0.62f, 0.62f, 0.66f);

    private readonly HeroGripRules _rules;
    private readonly HeroArm _off = new(1) { Visible = false };
    private readonly HeroArm _main = new(0) { Visible = false };

    private SkinDefinition _skin = null!;
    private HeroRig? _rig;
    private HeroGrip? _grip;
    private HeroHold _hold;

    public HeroArms(Node hero, HeroGripRules rules)
    {
        _rules = rules;
        _hold = rules.GetHold(null);
        hero.AddChild(_off);
        hero.AddChild(_main);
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
        if (skin.ArmsTexturePath is not { } armsPath)
        {
            return;
        }

        var arms = GD.Load<Texture2D>(armsPath);
        _main.Wear(arms);
        _off.Wear(arms);
    }

    public void Equip(ItemDefinition? weapon, ItemDefinition? shield)
    {
        _grip = weapon is null ? null : _rules.FindGrip(weapon.IconPath);
        _hold = _rules.GetHold(_grip);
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
        var aimAngle = frame.AffineInverse().BasisXform(Vector2.FromAngle(state.AimAngle)).Angle();
        var pose = HeroHandPose.Blend(
            _hold.Rest(shoulders, view, state.Swing),
            _hold.Aim(shoulders, aimAngle, state.Reach / _skin.BodyScale, _rig.ArmLength),
            state.Engagement);
        var mainBend = HeroArmBend.Reach(shoulders.Main, pose.Hand, _rig.ArmSegment, view.MainElbowSide);
        pose = pose with { Hand = mainBend.Hand };
        _main.Bend(mainBend, pose.Angle);
        PlaceWeapon(pose);
        PlaceOffArm(shoulders.Off, view, pose, state, aimAngle);
        _main.ShowBehindParent = IsMainArmBehind(view, state);
        _off.ShowBehindParent = view.HasOffArmBehind;
        _main.Modulate = body.Modulate;
        _off.Modulate = body.Modulate;
        WorldHand = frame * pose.Hand;
        WorldAngle = frame.BasisXform(Vector2.FromAngle(pose.Angle)).Angle();
    }

    public void Lift(Vector2 lift)
    {
        _main.Position += lift;
        _off.Position += lift;
    }

    private Transform2D PlaceFrame(Sprite2D body, bool isFlipped)
    {
        var scale = isFlipped ? new Vector2(-body.Scale.X, body.Scale.Y) : body.Scale;
        var frame = new Transform2D(body.Rotation, scale, 0f, body.Position);
        _main.Transform = frame;
        _off.Transform = frame;
        return frame;
    }

    private void PlaceWeapon(HeroHandPose pose)
    {
        if (_grip is not null)
        {
            _main.Weapon.Transform = _grip.PlaceArt(pose, _skin.WeaponScale / _skin.BodyScale);
        }
    }

    private void PlaceOffArm(Vector2 shoulder, HeroView view, HeroHandPose main, HeroArmsState state, float aimAngle)
    {
        var free = FindFreeHand(shoulder, view, state, aimAngle);
        var support = FindSupportStrength(state.Engagement);
        var target = support > 0f ? free.Lerp(FindSupportPoint(main), support) : free;
        var bend = HeroArmBend.Reach(shoulder, target, _rig!.ArmSegment, view.OffElbowSide);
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

    private Vector2 FindFreeHand(Vector2 shoulder, HeroView view, HeroArmsState state, float aimAngle)
    {
        if (!_off.Shield.Visible)
        {
            var sway = state.Swing * FreeHandSway;
            return shoulder + new Vector2(
                view.Side * (sway - 2f) + view.Front * 5f,
                _rig!.ArmLength * FreeHandDrop + view.Front * sway * 0.3f);
        }

        var guard = shoulder + new Vector2(view.Side * (20f + state.Swing * 3f) + view.Front * 2f, 28f + view.Front * 4f);
        var pushed = shoulder + Vector2.FromAngle(aimAngle) * _rig!.ArmLength * ShieldPush;
        return guard.Lerp(pushed, state.ShieldPush);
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
        return view.HasMainArmBehind && (state.Engagement < 0.5f || Mathf.Sin(state.AimAngle) < 0.3f);
    }
}
