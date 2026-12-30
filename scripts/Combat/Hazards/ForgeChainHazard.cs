using ArpgBase.Players;
using Godot;

namespace ArpgBase.Combat.Hazards;

public sealed class ForgeChainHazard(Vector2 origin, Vector2 destination, float width, float delay, float damage) : IHazard
{
    private const float PullSeconds = 0.6f;
    private const float PullSpeed = 640f;
    private const float ReleaseDistance = 74f;
    private const float LinkSpacing = 24f;

    private static readonly Color ChainColor = new(0.72f, 0.66f, 0.62f);
    private static readonly Color HotColor = new(1f, 0.5f, 0.16f);

    private readonly HashSet<Player> _hookedPlayers = [];
    private float _elapsedSeconds;
    private bool _hasStruck;

    public bool Advance(HazardField field, float elapsedSeconds)
    {
        _elapsedSeconds += elapsedSeconds;
        if (_elapsedSeconds < delay)
        {
            return false;
        }

        if (!_hasStruck)
        {
            _hasStruck = true;
            _hookedPlayers.UnionWith(field.FindLivingPlayers().Where(IsOnChain));
            field.HitPlayers(damage, 0f, _hookedPlayers.Contains);
        }

        foreach (var player in _hookedPlayers.Where(player => player.IsAlive))
        {
            var offset = origin - player.GlobalPosition;
            player.Pull(offset.Length() <= ReleaseDistance ? Vector2.Zero : offset.Normalized() * PullSpeed);
        }

        return _elapsedSeconds >= delay + PullSeconds;
    }

    public void Draw(HazardField field)
    {
        if (!_hasStruck)
        {
            field.DrawLine(origin, destination, new Color(HazardField.WarningColor, 0.2f), width);
            field.DrawLine(origin, destination, new Color(HazardField.WarningColor, 0.4f), width * _elapsedSeconds / delay);
            return;
        }

        var retreat = Mathf.Clamp((_elapsedSeconds - delay) / PullSeconds, 0f, 1f);
        var hook = destination.Lerp(origin, retreat);
        var direction = origin.DirectionTo(destination);
        var length = origin.DistanceTo(hook);
        for (var distance = 0f; distance < length; distance += LinkSpacing)
        {
            field.DrawCircle(origin + direction * distance, 10f, ChainColor.Darkened(0.45f));
            field.DrawCircle(origin + direction * distance, 6.5f, ChainColor);
        }

        field.DrawCircle(hook, 19f, HotColor.Darkened(0.4f));
        field.DrawCircle(hook, 13f, HotColor);
    }

    public HazardMessage Describe() =>
        HazardMessage.Of(HazardKind.ForgeChain, [origin, destination], width, delay, damage);

    private bool IsOnChain(Player player)
    {
        return Geometry2D.GetClosestPointToSegment(player.GlobalPosition, origin, destination)
            .DistanceTo(player.GlobalPosition) <= width / 2f;
    }
}
