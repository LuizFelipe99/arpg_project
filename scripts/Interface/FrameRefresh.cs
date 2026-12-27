using Godot;

namespace ArpgBase.Interface;

public sealed class FrameRefresh(Node owner, Action refresh)
{
    private bool _isPending;

    public void Request()
    {
        if (_isPending)
        {
            return;
        }

        _isPending = true;
        Callable.From(Run).CallDeferred();
    }

    private void Run()
    {
        _isPending = false;
        if (!GodotObject.IsInstanceValid(owner) || !owner.IsInsideTree())
        {
            return;
        }

        refresh();
    }
}
