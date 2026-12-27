using Godot;

namespace ArpgBase.Accounts;

public partial class ConnectionNotice : CanvasLayer
{
    private const int NoticeLayer = 100;
    private const int TopMargin = 10;
    private const double SuccessSeconds = 3d;

    private static readonly Color WarningColor = new(1f, 0.62f, 0.35f);
    private static readonly Color SuccessColor = new(0.5f, 0.88f, 0.54f);

    private readonly Label _label = new() { HorizontalAlignment = HorizontalAlignment.Center };

    private double _remainingSeconds;

    public override void _Ready()
    {
        Layer = NoticeLayer;
        _label.AddThemeFontSizeOverride("font_size", 17);
        _label.AddThemeConstantOverride("outline_size", 6);
        _label.AddThemeColorOverride("font_outline_color", Colors.Black);
        _label.MouseFilter = Control.MouseFilterEnum.Ignore;
        AddChild(_label);
        _label.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.TopWide, Control.LayoutPresetMode.KeepHeight, TopMargin);
        Visible = false;
    }

    public override void _Process(double delta)
    {
        if (_remainingSeconds <= 0d)
        {
            return;
        }

        _remainingSeconds -= delta;
        Visible = _remainingSeconds > 0d;
    }

    public void ShowDisconnected()
    {
        _remainingSeconds = 0d;
        Display(Localize("Sem conexão com o servidor. Seu progresso não está sendo salvo. Tentando de novo..."), WarningColor);
    }

    public void ShowWaiting()
    {
        _remainingSeconds = 0d;
        Display(Localize("Aguardando o servidor..."), Colors.White);
    }

    public void HideWaiting()
    {
        Visible = false;
    }

    public void ShowReconnected()
    {
        _remainingSeconds = SuccessSeconds;
        Display(Localize("Conexão de volta. Tudo salvo."), SuccessColor);
    }

    private void Display(string text, Color color)
    {
        _label.Text = text;
        _label.AddThemeColorOverride("font_color", color);
        Visible = true;
    }
}
