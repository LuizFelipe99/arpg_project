using ArpgBase.Core;
using ArpgBase.Persistence;
using ArpgBase.Players;
using Godot;

namespace ArpgBase.Interface;

public partial class CharacterCard : PanelContainer
{
    private const float PortraitSize = 84f;
    private static string DeleteText => Localize("Excluir");
    private static string ConfirmationText => Localize("Confirmar?");

    private static readonly Color BackgroundColor = new(0.11f, 0.1f, 0.15f, 0.95f);
    private static readonly Color BorderColor = new(0.45f, 0.34f, 0.2f);
    private static readonly Color DetailColor = new(0.72f, 0.69f, 0.8f);

    public event Action? PlayRequested;
    public event Action? DeletionConfirmed;

    public void Display(CharacterSave save, GameCatalog catalog)
    {
        var characterClass = catalog.GetClassOrDefault(save.ClassId);
        var difficulty = catalog.GetDifficultyOrDefault(save.DifficultyId);
        var town = catalog.GetTownOrDefault(save.HomeTownId);
        AddThemeStyleboxOverride("panel", CreateStyle());

        var portrait = new CharacterPortrait();
        portrait.Display(catalog.GetSkinOrDefault(save.SkinId, characterClass), PortraitSize);
        var description = new VBoxContainer
        {
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ShrinkCenter
        };
        description.AddChild(CreateLabel(save.Name, 20, Colors.White));
        description.AddChild(CreateLabel(Localize($"{characterClass.Name}  •  Nível {Character.LimitLevel(save.Level)}"), 14, DetailColor));
        description.AddChild(CreateLabel(
            Localize($"{difficulty.Name}  •  Ato {town.Act}, {town.Name}"), 13, Color.FromHtml(difficulty.ColorHex)));
        if (save.HighestRiftLevel > 0)
        {
            description.AddChild(CreateLabel(
                Localize($"Maior Fenda vencida: nível {save.HighestRiftLevel}"), 13, Color.FromHtml(catalog.Rifts.ColorHex)));
        }

        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 12);
        row.AddChild(portrait);
        row.AddChild(description);
        row.AddChild(CreateButtons());
        AddChild(row);
    }

    private static StyleBoxFlat CreateStyle()
    {
        var style = new StyleBoxFlat { BgColor = BackgroundColor, BorderColor = BorderColor };
        style.SetBorderWidthAll(2);
        style.SetCornerRadiusAll(4);
        style.SetContentMarginAll(8f);
        return style;
    }

    private static Label CreateLabel(string text, int fontSize, Color color)
    {
        var label = new Label { Text = text };
        label.AddThemeFontSizeOverride("font_size", fontSize);
        label.AddThemeColorOverride("font_color", color);
        return label;
    }

    private VBoxContainer CreateButtons()
    {
        var playButton = new Button { Text = Localize("Jogar"), CustomMinimumSize = new Vector2(116f, 40f) };
        playButton.Pressed += () => PlayRequested?.Invoke();
        var deleteButton = new Button { Text = DeleteText };
        deleteButton.Pressed += () => ConfirmDeletion(deleteButton);
        deleteButton.MouseExited += () => deleteButton.Text = DeleteText;

        var buttons = new VBoxContainer { SizeFlagsVertical = SizeFlags.ShrinkCenter };
        buttons.AddChild(playButton);
        buttons.AddChild(deleteButton);
        return buttons;
    }

    private void ConfirmDeletion(Button deleteButton)
    {
        if (deleteButton.Text == ConfirmationText)
        {
            DeletionConfirmed?.Invoke();
            return;
        }

        deleteButton.Text = ConfirmationText;
    }
}
