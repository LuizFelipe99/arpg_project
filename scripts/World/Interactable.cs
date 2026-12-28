using ArpgBase.Mobile;
using ArpgBase.Players;
using Godot;

namespace ArpgBase.World;

public partial class Interactable : Area2D
{
    private const float ClickRadius = 56f;

    private Label _promptLabel = null!;
    private Player? _nearbyPlayer;

    public event Action<Player>? PlayerApproached;
    public event Action? PlayerLeft;
    public event Action? Interacted;

    protected float ElapsedSeconds { get; private set; }

    public override void _Ready()
    {
        _promptLabel = GetNode<Label>("PromptLabel");
        _promptLabel.Text = MobilePlatform.HideKeys(_promptLabel.Text);
        _promptLabel.Visible = false;
        BodyEntered += HandleBodyEntered;
        BodyExited += HandleBodyExited;
    }

    public override void _Process(double delta)
    {
        ElapsedSeconds += (float)delta;
        QueueRedraw();
    }

    public override void _UnhandledInput(InputEvent inputEvent)
    {
        if (_nearbyPlayer is not { IsAlive: true } || Interacted is null)
        {
            return;
        }

        var isClicked = inputEvent.IsActionPressed("attack")
            && GetGlobalMousePosition().DistanceTo(GlobalPosition) <= ClickRadius;
        if (!isClicked && !inputEvent.IsActionPressed("interact"))
        {
            return;
        }

        GetViewport().SetInputAsHandled();
        Interacted.Invoke();
    }

    public override void _ExitTree()
    {
        _nearbyPlayer = null;
        _promptLabel.Visible = false;
    }

    public void SetPrompt(string prompt)
    {
        GetNode<Label>("PromptLabel").Text = MobilePlatform.HideKeys(prompt);
    }

    private void HandleBodyEntered(Node2D body)
    {
        if (body is not Player player)
        {
            return;
        }

        _nearbyPlayer = player;
        _promptLabel.Visible = true;
        PlayerApproached?.Invoke(player);
    }

    private void HandleBodyExited(Node2D body)
    {
        if (body != _nearbyPlayer)
        {
            return;
        }

        _nearbyPlayer = null;
        _promptLabel.Visible = false;
        PlayerLeft?.Invoke();
    }
}
