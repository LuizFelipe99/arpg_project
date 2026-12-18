using Godot;

namespace ArpgBase.Interface;

public partial class RiftLeavePrompt : PanelContainer
{
    private static readonly Vector2 ButtonSize = new(220f, 40f);

    private Action? _confirm;

    public void Initialize()
    {
        Visible = false;
        CustomMinimumSize = new Vector2(480f, 0f);
        var content = new VBoxContainer();
        content.AddThemeConstantOverride("separation", 14);
        var header = new PanelHeader();
        header.Initialize("Sair da Fenda?", Hide);
        content.AddChild(header);
        var message = new Label
        {
            Text = "Voltar para a cidade encerra a Fenda.\nO progresso e o tempo desta Fenda se perdem.",
            HorizontalAlignment = HorizontalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart
        };
        message.AddThemeFontSizeOverride("font_size", 15);
        content.AddChild(message);
        var buttons = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        buttons.AddThemeConstantOverride("separation", 12);
        buttons.AddChild(CreateButton("Encerrar e voltar", Confirm));
        buttons.AddChild(CreateButton("Continuar na Fenda", Hide));
        content.AddChild(buttons);
        AddChild(content);
    }

    public void Open(Action confirm)
    {
        _confirm = confirm;
        Visible = true;
    }

    private static Button CreateButton(string text, Action press)
    {
        var button = new Button { Text = text, FocusMode = FocusModeEnum.None, CustomMinimumSize = ButtonSize };
        button.Pressed += press;
        return button;
    }

    private void Confirm()
    {
        Hide();
        var confirm = _confirm;
        _confirm = null;
        confirm?.Invoke();
    }
}
