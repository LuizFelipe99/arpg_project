using Godot;

namespace ArpgBase.Visuals;

public static class Emissive
{
    private const string GroupName = "emissive_visuals";
    private const string ShaderParameter = "emission";

    private static Color _tint = Colors.White;

    public static void Register(CanvasItem item)
    {
        item.AddToGroup(GroupName);
        item.SelfModulate = _tint;
    }

    public static void Refresh(SceneTree tree, float emission)
    {
        _tint = new Color(emission, emission, emission);
        RenderingServer.GlobalShaderParameterSet(ShaderParameter, emission);
        tree.SetGroup(GroupName, "self_modulate", _tint);
    }
}
