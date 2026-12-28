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
    private const float NearRestAngle = 72f;
    private const float ComfortableStretch = 0.94f;

    public HeroShoulders TurnShoulders(HeroShoulders shoulders, float engagement)
    {
        return new HeroShoulders(
            shoulders.Main + Vector2.Right * PullShoulder * engagement,
            shoulders.Off + Vector2.Right * Mathf.Lerp(RestShift, BowShoulder, engagement));
    }

    public static HeroShoulders LeanTowardsBow(
        HeroShoulders shoulders, Vector2 bowHand, float armLength, float engagement)
    {
        var height = bowHand.Y - shoulders.Off.Y;
        var stretch = armLength * ComfortableStretch;
        var widest = Mathf.Sqrt(Mathf.Max(0f, stretch * stretch - height * height));
        var leaned = Mathf.Max(shoulders.Off.X, bowHand.X - widest);
        return shoulders with { Off = new Vector2(Mathf.Lerp(shoulders.Off.X, leaned, engagement), shoulders.Off.Y) };
    }

    public static HeroHandPose RestNear(HeroHandPose rest, float swing)
    {
        return rest with { Angle = Mathf.DegToRad(NearRestAngle - swing * RestSway) };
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
