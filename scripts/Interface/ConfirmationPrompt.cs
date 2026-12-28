using Godot;

namespace ArpgBase.Interface;

public sealed record PromptTexts(string Title, string ConfirmLabel, string CancelLabel);

public partial class ConfirmationPrompt : CenterContainer
{
    private const float PanelWidth = 480f;

    private static readonly Vector2 ButtonSize = new(220f, 40f);

    private readonly Label _messageLabel = new()
    {
        HorizontalAlignment = HorizontalAlignment.Center,
        AutowrapMode = TextServer.AutowrapMode.WordSmart,
        CustomMinimumSize = new Vector2(PanelWidth - 40f, 0f)
    };

    private Action? _confirm;

    public void Initialize(PromptTexts texts, Theme theme, StyleBox panelStyle)
    {
        Visible = false;
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var panel = new PanelContainer { Theme = theme, CustomMinimumSize = new Vector2(PanelWidth, 0f) };
        panel.AddThemeStyleboxOverride("panel", panelStyle);
        panel.AddChild(CreateContent(texts));
        AddChild(panel);
    }

    public void Open(string message, Action confirm)
    {
        _messageLabel.Text = message;
        _confirm = confirm;
        Visible = true;
    }

    private VBoxContainer CreateContent(PromptTexts texts)
    {
        var content = new VBoxContainer();
        content.AddThemeConstantOverride("separation", 14);
        var header = new PanelHeader();
        header.Initialize(texts.Title, Hide);
        content.AddChild(header);
        _messageLabel.AddThemeFontSizeOverride("font_size", 15);
        content.AddChild(_messageLabel);
        var buttons = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        buttons.AddThemeConstantOverride("separation", 12);
        buttons.AddChild(CreateButton(texts.ConfirmLabel, Confirm));
        buttons.AddChild(CreateButton(texts.CancelLabel, Hide));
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
