using System.Text.RegularExpressions;
using Godot;

namespace ArpgBase.Mobile;

public static class MobilePlatform
{
    private const string TestArgument = "--celular";
    private const int MaximumFramesPerSecond = 60;

    private static readonly Regex KeyHints = new(
        @"^\[F\](?: (?:ou clique|or click):)? | \[(?:C|K|J|Tab)\]| \((?:M|T|I|P|K|Tab)\)", RegexOptions.Compiled);

    private static readonly bool IsSimulated = OS.GetCmdlineUserArgs().Contains(TestArgument);

    public static bool IsActive { get; } = OS.HasFeature("mobile") || IsSimulated;

    public static void Configure()
    {
        if (!IsActive)
        {
            return;
        }

        Engine.MaxFps = MaximumFramesPerSecond;
        if (IsSimulated)
        {
            Input.EmulateTouchFromMouse = true;
        }
    }

    public static string HideKeys(string text)
    {
        return IsActive ? KeyHints.Replace(text, string.Empty) : text;
    }

    public static void Press(string action)
    {
        Input.ParseInputEvent(new InputEventAction { Action = action, Pressed = true });
        Input.ParseInputEvent(new InputEventAction { Action = action, Pressed = false });
    }
}
