using ArpgBase.Players;
using Godot;

namespace ArpgBase.Combat.Hazards;

public sealed class ShockwaveHazard(Vector2 origin, float windupSeconds, float damage, float speed, float reach) : IHazard
{
    private const float ShelterLength = 1400f;
    private const float WaveThickness = 26f;

    private static readonly Color WaveColor = new(0.86f, 0.62f, 0.32f);

    private readonly HashSet<Player> _checkedPlayers = [];
    private float _elapsedSeconds;

    private float WaveRadius => Mathf.Max(0f, _elapsedSeconds - windupSeconds) * speed;

    public bool Advance(HazardField field, float elapsedSeconds)
    {
        _elapsedSeconds += elapsedSeconds;
        if (_elapsedSeconds < windupSeconds)
        {
            return false;
        }

        foreach (var player in field.FindLivingPlayers().Where(player => player.GlobalPosition.DistanceTo(origin) <= WaveRadius).ToList())
        {
            StrikeOnce(field, player);
        }

        if (WaveRadius < reach)
        {
            return false;
        }

        field.ShatterRocks();
        return true;
    }

    private void StrikeOnce(HazardField field, Player player)
    {
        if (!_checkedPlayers.Add(player))
        {
            return;
        }

        if (field.Rocks.Any(rock => rock.Shelters(origin, player.GlobalPosition)))
        {
            field.Effects.ShowText(player.GlobalPosition + Vector2.Up * 50f, Localize("Protegido!"), HazardField.SafeColor, 18);
            return;
        }

        player.TakeDamage(damage, field.StrikingElement);
    }

    public void Draw(HazardField field)
    {
        if (_elapsedSeconds < windupSeconds)
        {
            DrawWindup(field, _elapsedSeconds / windupSeconds);
            return;
        }

        DrawShelters(field, 0.22f);
        var radius = WaveRadius;
        field.DrawArc(origin, radius, 0f, Mathf.Tau, 96, new Color(WaveColor, 0.85f), WaveThickness);
        field.DrawArc(origin, Mathf.Max(0f, radius - WaveThickness), 0f, Mathf.Tau, 96, new Color(WaveColor, 0.3f), WaveThickness);
    }

    private void DrawWindup(HazardField field, float progress)
    {
        field.DrawCircle(origin, reach, new Color(HazardField.WarningColor, 0.05f + 0.1f * progress));
        field.DrawArc(origin, 70f + 30f * progress, 0f, Mathf.Tau, 48, new Color(WaveColor, 0.9f), 6f);
        DrawShelters(field, 0.18f + 0.22f * progress);
    }

    private void DrawShelters(HazardField field, float opacity)
    {
        foreach (var rock in field.Rocks)
        {
            DrawShelter(field, rock, opacity);
        }
    }

    private void DrawShelter(HazardField field, HazardRock rock, float opacity)
    {
        var toRock = rock.Position - origin;
        var distance = toRock.Length();
        if (distance <= rock.Radius)
        {
            return;
        }

        var side = toRock.Orthogonal().Normalized() * rock.Radius;
        var nearLeft = rock.Position + side;
        var nearRight = rock.Position - side;
        var farLeft = origin + (nearLeft - origin).Normalized() * ShelterLength;
        var farRight = origin + (nearRight - origin).Normalized() * ShelterLength;
        field.DrawColoredPolygon([nearLeft, farLeft, farRight, nearRight], new Color(HazardField.SafeColor, opacity));
        field.DrawLine(nearLeft, farLeft, new Color(HazardField.SafeColor, opacity * 2.5f), 2f);
        field.DrawLine(nearRight, farRight, new Color(HazardField.SafeColor, opacity * 2.5f), 2f);
    }

    public HazardMessage Describe() =>
        HazardMessage.Of(HazardKind.Shockwave, [origin], windupSeconds, damage, speed, reach);
}
