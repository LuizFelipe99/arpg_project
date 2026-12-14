using ArpgBase.Core;
using Godot;

namespace ArpgBase.Combat;

public sealed class FlashLimiter
{
    private const double WindowSeconds = 1d;
    private const double MergeSeconds = 0.2d;
    private const int FullFlashesPerWindow = 3;
    private const int MaximumActiveFlashes = 6;
    private const float MergeDistanceRatio = 0.6f;
    private const float SoftIntensity = 0.35f;

    private readonly List<Flash> _recentFlashes = [];

    public float Admit(Vector2 position, float radius, int activeFlashCount)
    {
        if (!GameSettings.ReducesFlashes)
        {
            return 1f;
        }

        var now = Time.GetTicksMsec() / 1000d;
        _recentFlashes.RemoveAll(flash => now - flash.StartedAt > WindowSeconds);
        if (activeFlashCount >= MaximumActiveFlashes || OverlapsRecentFlash(position, radius, now))
        {
            return 0f;
        }

        var isFull = _recentFlashes.Count(flash => flash.IsFull) < FullFlashesPerWindow;
        _recentFlashes.Add(new Flash(position, radius, now, isFull));
        return isFull ? 1f : SoftIntensity;
    }

    private bool OverlapsRecentFlash(Vector2 position, float radius, double now)
    {
        return _recentFlashes.Any(flash => now - flash.StartedAt <= MergeSeconds
            && flash.Position.DistanceTo(position) < Mathf.Max(flash.Radius, radius) * MergeDistanceRatio);
    }

    private readonly record struct Flash(Vector2 Position, float Radius, double StartedAt, bool IsFull);
}
