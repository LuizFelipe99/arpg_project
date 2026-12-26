using ArpgBase.Quests;
using Godot;

namespace ArpgBase.World;

public static class VillagerArt
{
    private const char EmptyPixel = '.';

    public static ImageTexture Paint(VillagerRules rules, VillagerDefinition villager)
    {
        var image = Image.CreateEmpty(rules.Body[0].Length, rules.Body.Count, false, Image.Format.Rgba8);
        PaintLayer(image, rules.Body, rules, villager);
        foreach (var part in villager.Parts)
        {
            PaintLayer(image, rules.Parts[part], rules, villager);
        }

        return ImageTexture.CreateFromImage(image);
    }

    private static void PaintLayer(
        Image image, IReadOnlyList<string> rows, VillagerRules rules, VillagerDefinition villager)
    {
        for (var row = 0; row < rows.Count; row++)
        {
            for (var column = 0; column < rows[row].Length; column++)
            {
                if (rows[row][column] != EmptyPixel)
                {
                    image.SetPixel(column, row, FindColor(rows[row][column].ToString(), rules, villager));
                }
            }
        }
    }

    private static Color FindColor(string code, VillagerRules rules, VillagerDefinition villager)
    {
        return Color.FromHtml(villager.Colors.GetValueOrDefault(code) ?? rules.Colors[code]);
    }
}
