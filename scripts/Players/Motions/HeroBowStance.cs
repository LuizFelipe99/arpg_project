using Godot;

namespace ArpgBase.Players.Motions;

public sealed record HeroBowStance(
    int View,
    float BowX,
    float BowY,
    float Angle,
    bool IsEdgeOn,
    float PullX,
    float PullY,
    float BowElbow,
    float PullElbow,
    float BowShoulder,
    float PullShoulder,
    float RestAngle,
    float RestShift)
{
    private const float TiltShare = 0.6f;
    private const float WidestTurn = 35f;
    private const float RestSway = 5f;

    public HeroShoulders TurnShoulders(HeroShoulders shoulders, float engagement)
    {
        return new HeroShoulders(
            shoulders.Main + Vector2.Right * PullShoulder * engagement,
            shoulders.Off + Vector2.Right * Mathf.Lerp(RestShift, BowShoulder, engagement));
    }

    public HeroHandPose Rest(HeroHandPose rest, float swing)
    {
        return new HeroHandPose(
            rest.Hand + Vector2.Right * RestShift, Mathf.DegToRad(RestAngle + swing * RestSway));
    }

    public HeroHandPose Aim(HeroShoulders shoulders, HeroAim aim)
    {
        var tilt = FindTilt(aim);
        var hand = FindMiddle(shoulders) + new Vector2(BowX, BowY).Rotated(tilt);
        return new HeroHandPose(hand, Mathf.DegToRad(Angle) + (IsEdgeOn ? 0f : tilt));
    }

    public Vector2 FindNock(Vector2 restNock, HeroShoulders shoulders, float draw)
    {
        return restNock.Lerp(FindPullPoint(shoulders), Mathf.Min(draw, 1f));
    }

    public Vector2 FindPullPoint(HeroShoulders shoulders) => FindMiddle(shoulders) + new Vector2(PullX, PullY);

    private float FindTilt(HeroAim aim)
    {
        var view = new HeroView(View);
        var forward = new Vector2(view.Side, view.Front).Angle();
        var widest = Mathf.DegToRad(WidestTurn);
        return Mathf.Clamp(Mathf.AngleDifference(forward, aim.Angle + aim.Offset), -widest, widest) * TiltShare;
    }

    private static Vector2 FindMiddle(HeroShoulders shoulders) => (shoulders.Main + shoulders.Off) / 2f;
}
