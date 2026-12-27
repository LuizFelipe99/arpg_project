using Godot;

namespace ArpgBase.Interface;

public partial class RiftLeavePrompt : CenterContainer
{
    private const float PanelWidth = 480f;

    private static readonly Vector2 ButtonSize = new(220f, 40f);

    private Action? _confirm;

    public void Initialize(Theme theme, StyleBox panelStyle)
    {
        Visible = false;
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var panel = new PanelContainer { Theme = theme, CustomMinimumSize = new Vector2(PanelWidth, 0f) };
        panel.AddThemeStyleboxOverride("panel", panelStyle);
        panel.AddChild(CreateContent());
        AddChild(panel);
    }

    public void Open(Action confirm)
    {
        _confirm = confirm;
        Visible = true;
    }

    private VBoxContainer CreateContent()
    {
        var content = new VBoxContainer();
        content.AddThemeConstantOverride("separation", 14);
        var header = new PanelHeader();
        header.Initialize(Localize("Sair da Fenda?"), Hide);
        content.AddChild(header);
        var message = new Label
        {
            Text = Localize("Voltar para a cidade encerra a Fenda.\nO progresso e o tempo desta Fenda se perdem."),
            HorizontalAlignment = HorizontalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize = new Vector2(PanelWidth - 40f, 0f)
        };
        message.AddThemeFontSizeOverride("font_size", 15);
        content.AddChild(message);
        var buttons = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        buttons.AddThemeConstantOverride("separation", 12);
        buttons.AddChild(CreateButton(Localize("Encerrar e voltar"), Confirm));
        buttons.AddChild(CreateButton(Localize("Continuar na Fenda"), Hide));
        content.AddChild(buttons);
        return content;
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
