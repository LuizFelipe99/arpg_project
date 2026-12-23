using Godot;

namespace ArpgBase.Core;

public static class GameLog
{
    public static void Warn(string message) => GD.PushWarning(message);

    public static void ReportError(string message) => GD.PushError(message);
}
